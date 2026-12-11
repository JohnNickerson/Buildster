using CommandLine;

namespace AssimilationSoftware.Buildster.CLI.Options;

[Verb("gen-build-script", HelpText = "Generate a script to build each package of a project directly into its Integration folder")]
public class GenerateBuildScript
{
    [Option('p', "project", HelpText = "The name of the project to search for", Required = true)]
    public string Name{ get; set; }

}