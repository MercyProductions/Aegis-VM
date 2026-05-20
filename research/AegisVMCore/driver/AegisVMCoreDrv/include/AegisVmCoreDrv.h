#pragma once

#include <ntddk.h>
#include <ntstrsafe.h>
#include <intrin.h>
#include "AegisVmCoreIoctl.h"

#define AEGIS_DEVICE_NAME L"\\Device\\AegisVMCore"
#define AEGIS_SYMBOLIC_NAME L"\\DosDevices\\AegisVMCore"
#define AEGIS_BUILD_TAG "phase6-skeleton"

typedef struct _AEGIS_DRIVER_STATE {
    PDEVICE_OBJECT DeviceObject;
    FAST_MUTEX LabLock;
    PVOID LabVm;
    volatile LONG OpenHandleCount;
    volatile LONG VirtualizationActive;
    volatile LONG UnloadRequested;
    volatile LONG64 NextHandle;
} AEGIS_DRIVER_STATE, *PAEGIS_DRIVER_STATE;

extern AEGIS_DRIVER_STATE g_AegisState;

DRIVER_INITIALIZE DriverEntry;
DRIVER_UNLOAD AegisDriverUnload;

_Dispatch_type_(IRP_MJ_CREATE)
DRIVER_DISPATCH AegisDispatchCreateClose;

_Dispatch_type_(IRP_MJ_CLOSE)
DRIVER_DISPATCH AegisDispatchCreateClose;

_Dispatch_type_(IRP_MJ_DEVICE_CONTROL)
DRIVER_DISPATCH AegisDispatchDeviceControl;

VOID AegisQueryHostCapabilities(_Out_ PAEGIS_VMCORE_HOST_CAPS Caps);
VOID AegisLabShutdownAll(VOID);
NTSTATUS AegisLabCreateVm(_In_ PAEGIS_LAB_CREATE_VM_REQUEST Request, _Out_ PAEGIS_LAB_CREATE_VM_RESULT Result);
NTSTATUS AegisLabDestroyVm(_In_ PAEGIS_LAB_DESTROY_VM_REQUEST Request);
NTSTATUS AegisLabCreateVcpu(_In_ PAEGIS_LAB_CREATE_VCPU_REQUEST Request, _Out_ PAEGIS_LAB_CREATE_VCPU_RESULT Result);
NTSTATUS AegisLabLoadGuest(_In_ PAEGIS_LAB_LOAD_GUEST_REQUEST Request);
NTSTATUS AegisLabRunVcpu(_In_ PAEGIS_LAB_RUN_VCPU_REQUEST Request, _Out_ PAEGIS_LAB_RUN_VCPU_RESULT Result);
NTSTATUS AegisLabReadRegisters(_In_ PAEGIS_LAB_READ_REGISTERS_REQUEST Request, _Out_ PAEGIS_LAB_READ_REGISTERS_RESULT Result);
NTSTATUS AegisInitializeIntelVmx(VOID);
NTSTATUS AegisShutdownIntelVmx(VOID);
NTSTATUS AegisInitializeAmdSvm(VOID);
NTSTATUS AegisShutdownAmdSvm(VOID);
VOID AegisTelemetryWrite(_In_ UINT32 EventId, _In_ UINT64 Arg0, _In_ UINT64 Arg1, _In_ UINT64 Arg2, _In_ UINT64 Arg3);
ULONG AegisTelemetryRead(_Out_writes_bytes_(OutputLength) PVOID OutputBuffer, _In_ ULONG OutputLength);
