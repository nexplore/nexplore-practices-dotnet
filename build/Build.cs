using Nexplore.Practices.Build.Helpers;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.ProjectModel;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using Nuke.Common.Tools.GitVersion;

namespace Nexplore.Practices.Build;

partial class Build : NukeBuild
{
    public static int Main() => Execute<Build>(x => x.BuildPackAll);

    [GitVersion(UpdateBuildNumber = false)] readonly GitVersion GitVersion;

    private readonly Solution DotNetSolution =
        (RootDirectory / "dotnet/Nexplore.Practices.sln").ReadSolution();

    private AbsolutePath OutputDirectory => TemporaryDirectory / "output";
    private AbsolutePath TestResultDirectory => TemporaryDirectory / "test-results";

    Target Clean => _ => _
        .Executes(() =>
        {
            OutputDirectory.DeleteDirectory();
            TestResultDirectory.DeleteDirectory();
        });

    Target BuildDotNet => _ => _
        .DependsOn(Clean)
        .Executes(() =>
        {
            var assemblyVersion = GitVersion.PracticesAssemblyVersion();
            var assemblyFileVersion = GitVersion.PracticesAssemblyFileVersion();

            DotNetTasks.DotNetBuild(settings => settings
                .SetProjectFile(DotNetSolution)
                .SetConfiguration(Configuration.Release)
                .SetNoRestore(false)
                .SetWarningsAsErrors()
                .SetVerbosity(DotNetVerbosity.minimal)
                .SetVersion(assemblyVersion)
                .SetFileVersion(assemblyFileVersion)
            );
        });

    Target AnalyzeDotNet => _ => _
        .DependsOn(BuildDotNet)
        .Executes(() =>
        {
            DotNetTasks.DotNetFormat(s => s
                .EnableVerifyNoChanges()
                .SetProcessWorkingDirectory(DotNetSolution.Directory));
        });

    Target TestDotNet => _ => _
        .DependsOn(AnalyzeDotNet)
        .Executes(() =>
        {
            DotNetTasks.DotNetTest(settings => settings
                .SetProjectFile(DotNetSolution)
                .SetNoRestore(true)
                .SetNoBuild(true)
                .SetConfiguration(Configuration.Release)
                .SetResultsDirectory(TestResultDirectory)
                .SetLoggers("trx"));
        });

    Target PackDotNet => _ => _
        .DependsOn(TestDotNet)
        .Executes(() =>
        {
            var version = GitVersion.PracticesPackageVersion();
            var nugetDirectory = OutputDirectory / "nuget";

            DotNetTasks.DotNetPack(settings => settings
                .SetProject(DotNetSolution)
                .SetNoRestore(true)
                .SetNoBuild(true)
                .SetVerbosity(DotNetVerbosity.minimal)
                .SetConfiguration(Configuration.Release)
                .SetVersion(version)
                .SetOutputDirectory(nugetDirectory)
            );
        });

    Target BuildPackAll => _ => _
        .DependsOn(PackDotNet);
}
