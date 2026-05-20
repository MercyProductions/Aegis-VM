#include "AegisVmCoreDrv.h"

#define AEGIS_LAB_POOL_TAG 'LbGA'
#define AEGIS_LAB_MIN_MEMORY 0x4000
#define AEGIS_LAB_MAX_MEMORY 0x100000
#define AEGIS_LAB_TELEMETRY_VM_CREATED 200
#define AEGIS_LAB_TELEMETRY_VM_DESTROYED 201
#define AEGIS_LAB_TELEMETRY_VCPU_CREATED 202
#define AEGIS_LAB_TELEMETRY_GUEST_LOADED 203
#define AEGIS_LAB_TELEMETRY_RUN_BLOCKED 204

typedef struct _AEGIS_LAB_VCPU {
    UINT64 Handle;
    UINT32 Index;
    UINT32 Created;
    UINT32 ExitCount;
    UINT32 LastExitReason;
    AEGIS_LAB_REGISTERS Registers;
} AEGIS_LAB_VCPU, *PAEGIS_LAB_VCPU;

typedef struct _AEGIS_LAB_VM {
    UINT64 Handle;
    PVOID GuestMemory;
    UINT32 GuestMemoryBytes;
    UINT32 GuestCodeBytes;
    UINT64 GuestCodeRip;
    AEGIS_LAB_VCPU Vcpu;
} AEGIS_LAB_VM, *PAEGIS_LAB_VM;

static UINT32
AegisLabNormalizeMemorySize(
    _In_ UINT32 RequestedBytes
    )
{
    UINT32 size;

    size = RequestedBytes == 0 ? AEGISVMCORE_LAB_DEFAULT_MEMORY_SIZE : RequestedBytes;
    if (size < AEGIS_LAB_MIN_MEMORY) {
        size = AEGIS_LAB_MIN_MEMORY;
    }

    if (size > AEGIS_LAB_MAX_MEMORY) {
        size = AEGIS_LAB_MAX_MEMORY;
    }

    return (size + PAGE_SIZE - 1) & ~(PAGE_SIZE - 1);
}

static PAEGIS_LAB_VM
AegisLabFindVmLocked(
    _In_ UINT64 VmHandle
    )
{
    PAEGIS_LAB_VM vm;

    vm = (PAEGIS_LAB_VM)g_AegisState.LabVm;
    if (vm == NULL || vm->Handle != VmHandle) {
        return NULL;
    }

    return vm;
}

static VOID
AegisLabFreeVm(
    _In_opt_ PAEGIS_LAB_VM Vm
    )
{
    if (Vm == NULL) {
        return;
    }

    if (Vm->GuestMemory != NULL) {
        ExFreePoolWithTag(Vm->GuestMemory, AEGIS_LAB_POOL_TAG);
        Vm->GuestMemory = NULL;
    }

    ExFreePoolWithTag(Vm, AEGIS_LAB_POOL_TAG);
}

VOID
AegisLabShutdownAll(VOID)
{
    PAEGIS_LAB_VM vm;

    ExAcquireFastMutex(&g_AegisState.LabLock);
    vm = (PAEGIS_LAB_VM)g_AegisState.LabVm;
    g_AegisState.LabVm = NULL;
    ExReleaseFastMutex(&g_AegisState.LabLock);

    AegisLabFreeVm(vm);
}

NTSTATUS
AegisLabCreateVm(
    _In_ PAEGIS_LAB_CREATE_VM_REQUEST Request,
    _Out_ PAEGIS_LAB_CREATE_VM_RESULT Result
    )
{
    PAEGIS_LAB_VM vm;
    UINT32 guestMemoryBytes;
    NTSTATUS status;

    if (Request == NULL || Result == NULL || Request->Size < sizeof(AEGIS_LAB_CREATE_VM_REQUEST)) {
        return STATUS_INVALID_PARAMETER;
    }

    RtlZeroMemory(Result, sizeof(*Result));
    Result->Size = sizeof(*Result);
    Result->Version = 1;

    guestMemoryBytes = AegisLabNormalizeMemorySize(Request->GuestMemoryBytes);
    vm = (PAEGIS_LAB_VM)ExAllocatePool2(POOL_FLAG_NON_PAGED, sizeof(*vm), AEGIS_LAB_POOL_TAG);
    if (vm == NULL) {
        status = STATUS_INSUFFICIENT_RESOURCES;
        Result->NativeStatus = status;
        return status;
    }

    vm->GuestMemory = ExAllocatePool2(POOL_FLAG_NON_PAGED, guestMemoryBytes, AEGIS_LAB_POOL_TAG);
    if (vm->GuestMemory == NULL) {
        AegisLabFreeVm(vm);
        status = STATUS_INSUFFICIENT_RESOURCES;
        Result->NativeStatus = status;
        return status;
    }

    vm->Handle = (UINT64)InterlockedIncrement64(&g_AegisState.NextHandle);
    vm->GuestMemoryBytes = guestMemoryBytes;
    vm->GuestCodeRip = AEGISVMCORE_LAB_DEFAULT_RIP;

    ExAcquireFastMutex(&g_AegisState.LabLock);
    if (g_AegisState.LabVm != NULL) {
        ExReleaseFastMutex(&g_AegisState.LabLock);
        AegisLabFreeVm(vm);
        status = STATUS_DEVICE_BUSY;
        Result->NativeStatus = status;
        return status;
    }

    g_AegisState.LabVm = vm;
    ExReleaseFastMutex(&g_AegisState.LabLock);

    Result->VmHandle = vm->Handle;
    Result->GuestMemoryBytes = vm->GuestMemoryBytes;
    Result->MaxGuestCodeBytes = AEGISVMCORE_LAB_MAX_GUEST_CODE;
    Result->GuestPhysicalBase = 0;
    Result->GuestCodeRip = vm->GuestCodeRip;
    Result->NativeStatus = STATUS_SUCCESS;

    AegisTelemetryWrite(AEGIS_LAB_TELEMETRY_VM_CREATED, vm->Handle, guestMemoryBytes, 0, 0);
    return STATUS_SUCCESS;
}

NTSTATUS
AegisLabDestroyVm(
    _In_ PAEGIS_LAB_DESTROY_VM_REQUEST Request
    )
{
    PAEGIS_LAB_VM vm;

    if (Request == NULL || Request->Size < sizeof(AEGIS_LAB_DESTROY_VM_REQUEST)) {
        return STATUS_INVALID_PARAMETER;
    }

    ExAcquireFastMutex(&g_AegisState.LabLock);
    vm = AegisLabFindVmLocked(Request->VmHandle);
    if (vm == NULL) {
        ExReleaseFastMutex(&g_AegisState.LabLock);
        return STATUS_NOT_FOUND;
    }

    g_AegisState.LabVm = NULL;
    ExReleaseFastMutex(&g_AegisState.LabLock);

    AegisTelemetryWrite(AEGIS_LAB_TELEMETRY_VM_DESTROYED, vm->Handle, 0, 0, 0);
    AegisLabFreeVm(vm);
    return STATUS_SUCCESS;
}

NTSTATUS
AegisLabCreateVcpu(
    _In_ PAEGIS_LAB_CREATE_VCPU_REQUEST Request,
    _Out_ PAEGIS_LAB_CREATE_VCPU_RESULT Result
    )
{
    PAEGIS_LAB_VM vm;
    NTSTATUS status = STATUS_SUCCESS;

    if (Request == NULL || Result == NULL || Request->Size < sizeof(AEGIS_LAB_CREATE_VCPU_REQUEST)) {
        return STATUS_INVALID_PARAMETER;
    }

    RtlZeroMemory(Result, sizeof(*Result));
    Result->Size = sizeof(*Result);
    Result->Version = 1;

    ExAcquireFastMutex(&g_AegisState.LabLock);
    vm = AegisLabFindVmLocked(Request->VmHandle);
    if (vm == NULL) {
        status = STATUS_NOT_FOUND;
    } else if (Request->VcpuIndex != 0) {
        status = STATUS_INVALID_PARAMETER;
    } else {
        vm->Vcpu.Handle = (UINT64)InterlockedIncrement64(&g_AegisState.NextHandle);
        vm->Vcpu.Index = 0;
        vm->Vcpu.Created = 1;
        vm->Vcpu.ExitCount = 0;
        vm->Vcpu.LastExitReason = AegisLabExitNone;
        vm->Vcpu.Registers.Rip = vm->GuestCodeRip;
        vm->Vcpu.Registers.Rsp = vm->GuestMemoryBytes - 0x10;
        vm->Vcpu.Registers.Rflags = 0x2;
        Result->VmHandle = vm->Handle;
        Result->VcpuHandle = vm->Vcpu.Handle;
        Result->VcpuIndex = 0;
        Result->Registers = vm->Vcpu.Registers;
    }
    ExReleaseFastMutex(&g_AegisState.LabLock);

    Result->NativeStatus = status;
    if (NT_SUCCESS(status)) {
        AegisTelemetryWrite(AEGIS_LAB_TELEMETRY_VCPU_CREATED, Result->VmHandle, Result->VcpuHandle, 0, 0);
    }

    return status;
}

NTSTATUS
AegisLabLoadGuest(
    _In_ PAEGIS_LAB_LOAD_GUEST_REQUEST Request
    )
{
    PAEGIS_LAB_VM vm;
    PUCHAR destination;
    NTSTATUS status = STATUS_SUCCESS;

    if (Request == NULL || Request->Size < sizeof(AEGIS_LAB_LOAD_GUEST_REQUEST)) {
        return STATUS_INVALID_PARAMETER;
    }

    if (Request->GuestCodeBytes == 0 || Request->GuestCodeBytes > AEGISVMCORE_LAB_MAX_GUEST_CODE) {
        return STATUS_INVALID_PARAMETER;
    }

    ExAcquireFastMutex(&g_AegisState.LabLock);
    vm = AegisLabFindVmLocked(Request->VmHandle);
    if (vm == NULL) {
        status = STATUS_NOT_FOUND;
    } else if (Request->GuestRip >= vm->GuestMemoryBytes ||
        Request->GuestRip + Request->GuestCodeBytes > vm->GuestMemoryBytes) {
        status = STATUS_INVALID_PARAMETER;
    } else {
        destination = (PUCHAR)vm->GuestMemory + Request->GuestRip;
        RtlCopyMemory(destination, Request->GuestCode, Request->GuestCodeBytes);
        vm->GuestCodeBytes = Request->GuestCodeBytes;
        vm->GuestCodeRip = Request->GuestRip;
        if (vm->Vcpu.Created != 0) {
            vm->Vcpu.Registers.Rip = Request->GuestRip;
        }
    }
    ExReleaseFastMutex(&g_AegisState.LabLock);

    if (NT_SUCCESS(status)) {
        AegisTelemetryWrite(AEGIS_LAB_TELEMETRY_GUEST_LOADED, Request->VmHandle, Request->GuestRip, Request->GuestCodeBytes, 0);
    }

    return status;
}

NTSTATUS
AegisLabRunVcpu(
    _In_ PAEGIS_LAB_RUN_VCPU_REQUEST Request,
    _Out_ PAEGIS_LAB_RUN_VCPU_RESULT Result
    )
{
    PAEGIS_LAB_VM vm;
    NTSTATUS status = STATUS_SUCCESS;

    if (Request == NULL || Result == NULL || Request->Size < sizeof(AEGIS_LAB_RUN_VCPU_REQUEST)) {
        return STATUS_INVALID_PARAMETER;
    }

    RtlZeroMemory(Result, sizeof(*Result));
    Result->Size = sizeof(*Result);
    Result->Version = 1;

    ExAcquireFastMutex(&g_AegisState.LabLock);
    vm = AegisLabFindVmLocked(Request->VmHandle);
    if (vm == NULL) {
        status = STATUS_NOT_FOUND;
    } else if (vm->Vcpu.Created == 0 || vm->Vcpu.Handle != Request->VcpuHandle) {
        status = STATUS_INVALID_PARAMETER;
    } else if (vm->GuestCodeBytes == 0) {
        status = STATUS_INVALID_DEVICE_STATE;
    } else {
        vm->Vcpu.ExitCount++;
#if defined(AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS)
        vm->Vcpu.LastExitReason = AegisLabExitNotImplemented;
        Result->NativeStatus = STATUS_NOT_IMPLEMENTED;
#else
        vm->Vcpu.LastExitReason = AegisLabExitUnsafeGateClosed;
        Result->NativeStatus = STATUS_NOT_SUPPORTED;
#endif
        Result->VmHandle = vm->Handle;
        Result->VcpuHandle = vm->Vcpu.Handle;
        Result->ExitReason = vm->Vcpu.LastExitReason;
        Result->ExitCount = vm->Vcpu.ExitCount;
        Result->Registers = vm->Vcpu.Registers;
    }
    ExReleaseFastMutex(&g_AegisState.LabLock);

    if (!NT_SUCCESS(status)) {
        Result->NativeStatus = status;
        return status;
    }

    AegisTelemetryWrite(AEGIS_LAB_TELEMETRY_RUN_BLOCKED, Result->VmHandle, Result->VcpuHandle, Result->ExitReason, Result->NativeStatus);
    return STATUS_SUCCESS;
}

NTSTATUS
AegisLabReadRegisters(
    _In_ PAEGIS_LAB_READ_REGISTERS_REQUEST Request,
    _Out_ PAEGIS_LAB_READ_REGISTERS_RESULT Result
    )
{
    PAEGIS_LAB_VM vm;
    NTSTATUS status = STATUS_SUCCESS;

    if (Request == NULL || Result == NULL || Request->Size < sizeof(AEGIS_LAB_READ_REGISTERS_REQUEST)) {
        return STATUS_INVALID_PARAMETER;
    }

    RtlZeroMemory(Result, sizeof(*Result));
    Result->Size = sizeof(*Result);
    Result->Version = 1;

    ExAcquireFastMutex(&g_AegisState.LabLock);
    vm = AegisLabFindVmLocked(Request->VmHandle);
    if (vm == NULL) {
        status = STATUS_NOT_FOUND;
    } else if (vm->Vcpu.Created == 0 || vm->Vcpu.Handle != Request->VcpuHandle) {
        status = STATUS_INVALID_PARAMETER;
    } else {
        Result->VmHandle = vm->Handle;
        Result->VcpuHandle = vm->Vcpu.Handle;
        Result->Registers = vm->Vcpu.Registers;
    }
    ExReleaseFastMutex(&g_AegisState.LabLock);

    Result->NativeStatus = status;
    return status;
}
