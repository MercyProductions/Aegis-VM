#include "AegisVmCoreDrv.h"

#define AEGIS_CPU_VENDOR_UNKNOWN 0
#define AEGIS_CPU_VENDOR_INTEL 1
#define AEGIS_CPU_VENDOR_AMD 2

static UINT32
AegisDetectCpuVendor(VOID)
{
    int regs[4] = { 0 };
    char vendor[13] = { 0 };

    __cpuid(regs, 0);
    RtlCopyMemory(&vendor[0], &regs[1], sizeof(UINT32));
    RtlCopyMemory(&vendor[4], &regs[3], sizeof(UINT32));
    RtlCopyMemory(&vendor[8], &regs[2], sizeof(UINT32));

    if (RtlCompareMemory(vendor, "GenuineIntel", 12) == 12) {
        return AEGIS_CPU_VENDOR_INTEL;
    }

    if (RtlCompareMemory(vendor, "AuthenticAMD", 12) == 12) {
        return AEGIS_CPU_VENDOR_AMD;
    }

    return AEGIS_CPU_VENDOR_UNKNOWN;
}

VOID
AegisQueryHostCapabilities(
    _Out_ PAEGIS_VMCORE_HOST_CAPS Caps
    )
{
    int leaf1[4] = { 0 };
    int amdExt[4] = { 0 };
    int maxExt[4] = { 0 };

    RtlZeroMemory(Caps, sizeof(*Caps));
    Caps->Size = sizeof(*Caps);
    Caps->Version = 1;
    Caps->CpuVendor = AegisDetectCpuVendor();

    __cpuid(leaf1, 1);
    Caps->SupportsVmx = ((leaf1[2] & (1 << 5)) != 0) ? 1 : 0;
    Caps->HypervisorPresent = ((leaf1[2] & (1 << 31)) != 0) ? 1 : 0;

    __cpuid(maxExt, 0x80000000);
    if ((UINT32)maxExt[0] >= 0x80000001) {
        __cpuid(amdExt, 0x80000001);
        Caps->SupportsSvm = ((amdExt[2] & (1 << 2)) != 0) ? 1 : 0;
    }

    Caps->SupportsSlat = ExIsProcessorFeaturePresent(PF_SECOND_LEVEL_ADDRESS_TRANSLATION) ? 1 : 0;
    Caps->FirmwareVirtualizationEnabled = ExIsProcessorFeaturePresent(PF_VIRT_FIRMWARE_ENABLED) ? 1 : 0;
}

