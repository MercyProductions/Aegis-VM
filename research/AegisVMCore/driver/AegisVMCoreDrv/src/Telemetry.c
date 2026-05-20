#include "AegisVmCoreDrv.h"

#define AEGIS_TELEMETRY_CAPACITY 128

static AEGIS_VMCORE_TELEMETRY_RECORD g_Telemetry[AEGIS_TELEMETRY_CAPACITY];
static volatile LONG64 g_TelemetrySequence = 0;

VOID
AegisTelemetryWrite(
    _In_ UINT32 EventId,
    _In_ UINT64 Arg0,
    _In_ UINT64 Arg1,
    _In_ UINT64 Arg2,
    _In_ UINT64 Arg3
    )
{
    LARGE_INTEGER qpc;
    LONG64 sequence;
    LONG index;
    PAEGIS_VMCORE_TELEMETRY_RECORD record;

    sequence = InterlockedIncrement64(&g_TelemetrySequence);
    index = (LONG)(sequence % AEGIS_TELEMETRY_CAPACITY);
    KeQueryPerformanceCounter(&qpc);

    record = &g_Telemetry[index];
    record->Size = sizeof(*record);
    record->Version = 1;
    record->Sequence = (UINT64)sequence;
    record->TimestampQpc = (UINT64)qpc.QuadPart;
    record->EventId = EventId;
    record->Severity = 1;
    record->Arg0 = Arg0;
    record->Arg1 = Arg1;
    record->Arg2 = Arg2;
    record->Arg3 = Arg3;
}

ULONG
AegisTelemetryRead(
    _Out_writes_bytes_(OutputLength) PVOID OutputBuffer,
    _In_ ULONG OutputLength
    )
{
    ULONG bytesToCopy;

    if (OutputBuffer == NULL || OutputLength == 0) {
        return 0;
    }

    bytesToCopy = min(OutputLength, sizeof(g_Telemetry));
    RtlCopyMemory(OutputBuffer, g_Telemetry, bytesToCopy);
    return bytesToCopy;
}

