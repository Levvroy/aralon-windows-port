// Identitas pembuat port. Satu-satunya tempat nama dan tautan: dipakai tombol menu utama, panel F10, log, properti DLL, dan properti exe.
using System.Reflection;
[assembly: AssemblyTitle(PortInfo.Credit)]
[assembly: AssemblyDescription(PortInfo.Url)]
[assembly: AssemblyCompany(PortInfo.Name)]
[assembly: AssemblyCopyright(PortInfo.Credit + " - " + PortInfo.Url)]
internal static class PortInfo
{
    public const string Name = "Levvroy";
    public const string Url = "https://github.com/Levvroy";
    public const string Button = "Rebuilt by Levvroy";
    public const string Credit = "Windows port with added gameplay features by Levvroy";
}
