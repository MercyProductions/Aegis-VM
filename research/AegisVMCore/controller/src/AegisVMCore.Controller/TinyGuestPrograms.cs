namespace AegisVMCore.Controller;

public static class TinyGuestPrograms
{
    public static TinyGuestProgram CpuidOutHlt()
    {
        return new TinyGuestProgram(
            "cpuid-out-hlt",
            AegisVmCoreConstants.LabDefaultGuestRip,
            [
                0x0F, 0xA2,       // cpuid
                0xB0, 0x41,       // mov al, 'A'
                0xE6, 0xE9,       // out 0xE9, al
                0xF4              // hlt
            ],
            [
                "cpuid",
                "mov al, 0x41",
                "out 0xE9, al",
                "hlt"
            ]);
    }
}
