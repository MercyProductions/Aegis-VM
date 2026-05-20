#include "AegisVmCoreDrv.h"

static NTSTATUS
AegisComplete(
    _Inout_ PIRP Irp,
    _In_ NTSTATUS Status,
    _In_ ULONG_PTR Information
    )
{
    Irp->IoStatus.Status = Status;
    Irp->IoStatus.Information = Information;
    IoCompleteRequest(Irp, IO_NO_INCREMENT);
    return Status;
}

NTSTATUS
AegisDispatchCreateClose(
    _In_ PDEVICE_OBJECT DeviceObject,
    _Inout_ PIRP Irp
    )
{
    PIO_STACK_LOCATION stack;

    UNREFERENCED_PARAMETER(DeviceObject);

    stack = IoGetCurrentIrpStackLocation(Irp);
    if (stack->MajorFunction == IRP_MJ_CREATE) {
        if (InterlockedCompareExchange(&g_AegisState.UnloadRequested, 0, 0) != 0) {
            return AegisComplete(Irp, STATUS_DELETE_PENDING, 0);
        }

        InterlockedIncrement(&g_AegisState.OpenHandleCount);
    } else if (stack->MajorFunction == IRP_MJ_CLOSE) {
        InterlockedDecrement(&g_AegisState.OpenHandleCount);
    }

    return AegisComplete(Irp, STATUS_SUCCESS, 0);
}

NTSTATUS
AegisDispatchDeviceControl(
    _In_ PDEVICE_OBJECT DeviceObject,
    _Inout_ PIRP Irp
    )
{
    PIO_STACK_LOCATION stack;
    ULONG ioctl;
    PVOID buffer;
    ULONG inputLength;
    ULONG outputLength;
    ULONG_PTR information = 0;
    NTSTATUS status = STATUS_INVALID_DEVICE_REQUEST;

    UNREFERENCED_PARAMETER(DeviceObject);

    stack = IoGetCurrentIrpStackLocation(Irp);
    ioctl = stack->Parameters.DeviceIoControl.IoControlCode;
    buffer = Irp->AssociatedIrp.SystemBuffer;
    inputLength = stack->Parameters.DeviceIoControl.InputBufferLength;
    outputLength = stack->Parameters.DeviceIoControl.OutputBufferLength;

    switch (ioctl) {
    case AEGIS_IOCTL_GET_VERSION:
        if (outputLength < sizeof(AEGIS_VMCORE_VERSION)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        RtlZeroMemory(buffer, outputLength);
        ((PAEGIS_VMCORE_VERSION)buffer)->Size = sizeof(AEGIS_VMCORE_VERSION);
        ((PAEGIS_VMCORE_VERSION)buffer)->Version = 1;
        ((PAEGIS_VMCORE_VERSION)buffer)->AbiMajor = AEGISVMCORE_ABI_MAJOR;
        ((PAEGIS_VMCORE_VERSION)buffer)->AbiMinor = AEGISVMCORE_ABI_MINOR;
        ((PAEGIS_VMCORE_VERSION)buffer)->DriverFlags = 0;
        RtlStringCbCopyA(((PAEGIS_VMCORE_VERSION)buffer)->BuildTag, sizeof(((PAEGIS_VMCORE_VERSION)buffer)->BuildTag), AEGIS_BUILD_TAG);
        information = sizeof(AEGIS_VMCORE_VERSION);
        status = STATUS_SUCCESS;
        break;

    case AEGIS_IOCTL_QUERY_HOST_CAPS:
        if (outputLength < sizeof(AEGIS_VMCORE_HOST_CAPS)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        RtlZeroMemory(buffer, outputLength);
        AegisQueryHostCapabilities((PAEGIS_VMCORE_HOST_CAPS)buffer);
        information = sizeof(AEGIS_VMCORE_HOST_CAPS);
        status = STATUS_SUCCESS;
        break;

    case AEGIS_IOCTL_INITIALIZE_VIRTUALIZATION:
#if defined(AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS)
        status = AegisInitializeIntelVmx();
        if (!NT_SUCCESS(status)) {
            status = AegisInitializeAmdSvm();
        }
        if (NT_SUCCESS(status)) {
            InterlockedExchange(&g_AegisState.VirtualizationActive, 1);
        }
#else
        status = STATUS_NOT_SUPPORTED;
#endif
        AegisTelemetryWrite(100, (UINT64)status, 0, 0, 0);
        break;

    case AEGIS_IOCTL_SHUTDOWN_VIRTUALIZATION:
        (VOID)AegisShutdownIntelVmx();
        (VOID)AegisShutdownAmdSvm();
        InterlockedExchange(&g_AegisState.VirtualizationActive, 0);
        AegisTelemetryWrite(101, 0, 0, 0, 0);
        status = STATUS_SUCCESS;
        break;

    case AEGIS_IOCTL_READ_TELEMETRY:
        information = AegisTelemetryRead(buffer, outputLength);
        status = STATUS_SUCCESS;
        break;

    case AEGIS_IOCTL_LAB_CREATE_VM:
        if (inputLength < sizeof(AEGIS_LAB_CREATE_VM_REQUEST) || outputLength < sizeof(AEGIS_LAB_CREATE_VM_RESULT)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        status = AegisLabCreateVm((PAEGIS_LAB_CREATE_VM_REQUEST)buffer, (PAEGIS_LAB_CREATE_VM_RESULT)buffer);
        information = sizeof(AEGIS_LAB_CREATE_VM_RESULT);
        break;

    case AEGIS_IOCTL_LAB_DESTROY_VM:
        if (inputLength < sizeof(AEGIS_LAB_DESTROY_VM_REQUEST)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        status = AegisLabDestroyVm((PAEGIS_LAB_DESTROY_VM_REQUEST)buffer);
        break;

    case AEGIS_IOCTL_LAB_CREATE_VCPU:
        if (inputLength < sizeof(AEGIS_LAB_CREATE_VCPU_REQUEST) || outputLength < sizeof(AEGIS_LAB_CREATE_VCPU_RESULT)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        status = AegisLabCreateVcpu((PAEGIS_LAB_CREATE_VCPU_REQUEST)buffer, (PAEGIS_LAB_CREATE_VCPU_RESULT)buffer);
        information = sizeof(AEGIS_LAB_CREATE_VCPU_RESULT);
        break;

    case AEGIS_IOCTL_LAB_LOAD_GUEST:
        if (inputLength < sizeof(AEGIS_LAB_LOAD_GUEST_REQUEST)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        status = AegisLabLoadGuest((PAEGIS_LAB_LOAD_GUEST_REQUEST)buffer);
        break;

    case AEGIS_IOCTL_LAB_RUN_VCPU:
        if (inputLength < sizeof(AEGIS_LAB_RUN_VCPU_REQUEST) || outputLength < sizeof(AEGIS_LAB_RUN_VCPU_RESULT)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        status = AegisLabRunVcpu((PAEGIS_LAB_RUN_VCPU_REQUEST)buffer, (PAEGIS_LAB_RUN_VCPU_RESULT)buffer);
        information = sizeof(AEGIS_LAB_RUN_VCPU_RESULT);
        break;

    case AEGIS_IOCTL_LAB_READ_REGISTERS:
        if (inputLength < sizeof(AEGIS_LAB_READ_REGISTERS_REQUEST) || outputLength < sizeof(AEGIS_LAB_READ_REGISTERS_RESULT)) {
            status = STATUS_BUFFER_TOO_SMALL;
            break;
        }

        status = AegisLabReadRegisters((PAEGIS_LAB_READ_REGISTERS_REQUEST)buffer, (PAEGIS_LAB_READ_REGISTERS_RESULT)buffer);
        information = sizeof(AEGIS_LAB_READ_REGISTERS_RESULT);
        break;

    default:
        status = STATUS_INVALID_DEVICE_REQUEST;
        break;
    }

    return AegisComplete(Irp, status, information);
}
