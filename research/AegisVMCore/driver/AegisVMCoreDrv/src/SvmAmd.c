#include "AegisVmCoreDrv.h"

NTSTATUS
AegisInitializeAmdSvm(VOID)
{
#if defined(AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS)
    /*
        Phase 6 implementation gate:
        - Validate CPUID SVM support.
        - Validate firmware has not disabled SVM.
        - Enable EFER.SVME where safe.
        - Allocate host save area and VMCB structures.
        - Prepare intercepts for CPUID, MSR, I/O, HLT, and shutdown.

        This block is intentionally not implemented in the skeleton build.
    */
    return STATUS_NOT_IMPLEMENTED;
#else
    return STATUS_NOT_SUPPORTED;
#endif
}

NTSTATUS
AegisShutdownAmdSvm(VOID)
{
#if defined(AEGIS_ENABLE_UNSAFE_VMX_SVM_EXPERIMENTS)
    /*
        Stop all vCPU loops before clearing SVM state and freeing host save
        areas or VMCB allocations.
    */
    return STATUS_SUCCESS;
#else
    return STATUS_SUCCESS;
#endif
}

