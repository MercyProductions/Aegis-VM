#include "AegisVmCoreDrv.h"

AEGIS_DRIVER_STATE g_AegisState = { 0 };

NTSTATUS
DriverEntry(
    _In_ PDRIVER_OBJECT DriverObject,
    _In_ PUNICODE_STRING RegistryPath
    )
{
    UNREFERENCED_PARAMETER(RegistryPath);

    NTSTATUS status;
    UNICODE_STRING deviceName;
    UNICODE_STRING symbolicName;
    PDEVICE_OBJECT deviceObject = NULL;

    RtlInitUnicodeString(&deviceName, AEGIS_DEVICE_NAME);
    status = IoCreateDevice(
        DriverObject,
        0,
        &deviceName,
        FILE_DEVICE_UNKNOWN,
        FILE_DEVICE_SECURE_OPEN,
        FALSE,
        &deviceObject);

    if (!NT_SUCCESS(status)) {
        return status;
    }

    RtlInitUnicodeString(&symbolicName, AEGIS_SYMBOLIC_NAME);
    status = IoCreateSymbolicLink(&symbolicName, &deviceName);
    if (!NT_SUCCESS(status)) {
        IoDeleteDevice(deviceObject);
        return status;
    }

    DriverObject->DriverUnload = AegisDriverUnload;
    DriverObject->MajorFunction[IRP_MJ_CREATE] = AegisDispatchCreateClose;
    DriverObject->MajorFunction[IRP_MJ_CLOSE] = AegisDispatchCreateClose;
    DriverObject->MajorFunction[IRP_MJ_DEVICE_CONTROL] = AegisDispatchDeviceControl;

    g_AegisState.DeviceObject = deviceObject;
    ExInitializeFastMutex(&g_AegisState.LabLock);
    g_AegisState.LabVm = NULL;
    g_AegisState.OpenHandleCount = 0;
    g_AegisState.VirtualizationActive = 0;
    g_AegisState.UnloadRequested = 0;
    g_AegisState.NextHandle = 0xA700;

    AegisTelemetryWrite(1, 0, 0, 0, 0);
    return STATUS_SUCCESS;
}

VOID
AegisDriverUnload(
    _In_ PDRIVER_OBJECT DriverObject
    )
{
    UNICODE_STRING symbolicName;

    InterlockedExchange(&g_AegisState.UnloadRequested, 1);

    if (InterlockedCompareExchange(&g_AegisState.VirtualizationActive, 0, 0) != 0) {
        (VOID)AegisShutdownIntelVmx();
        (VOID)AegisShutdownAmdSvm();
        InterlockedExchange(&g_AegisState.VirtualizationActive, 0);
    }

    AegisLabShutdownAll();
    AegisTelemetryWrite(2, (UINT64)g_AegisState.OpenHandleCount, 0, 0, 0);

    RtlInitUnicodeString(&symbolicName, AEGIS_SYMBOLIC_NAME);
    IoDeleteSymbolicLink(&symbolicName);

    if (DriverObject->DeviceObject != NULL) {
        IoDeleteDevice(DriverObject->DeviceObject);
    }
}
