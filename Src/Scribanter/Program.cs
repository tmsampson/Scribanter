using Scribanter.Core;

namespace Scribanter;

class CommandLineOptions
{
	[Clap.Option("template", HelpText = "Scriban template file to render (required unless --inline or --job is used)")]
	public string TemplatePath { get; set; } = string.Empty;
	[Clap.Option("inline", HelpText = "Inline Scriban source to render, alternative to --template (best kept to short fragments)")]
	public string? InlineTemplate { get; set; } = null;
	[Clap.Option("output", HelpText = "File to output rendered template (required unless --stdout or --job is used)")]
	public string OutputPath { get; set; } = string.Empty;
	[Clap.Option("stdout", HelpText = "Write rendered output to stdout instead of a file, alternative to --output")]
	public bool OutputToStdout { get; set; } = false;
	[Clap.Option("model", HelpText = "JSON data model injected into template when rendering")]
	public string? ModelPath { get; set; } = null;
	[Clap.Option("job", HelpText = "A job file including one or more rendering tasks (overrides all other options)")]
	public string? JobPath { get; set; } = null;
	// Declared for usage text only; --token is repeatable, so values are extracted before Clap parsing
	[Clap.Option("token", HelpText = "Named token in the form name=value, injected into the model (repeatable, overrides --model values)")]
	public string? Token { get; set; } = null;
}

public class Program
{
	public static int Main(string[] args)
	{
		// Extract repeatable --token arguments (Clap only supports single-occurrence options)
		Dictionary<string, string> tokens = [];
		if (!TryExtractTokens(args, tokens, out string[] remainingArgs))
		{
			return -1;
		}

		// Parse command line arguments
		CommandLineOptions options = new();
		Clap.Parser parser = new(options);
		if (!parser.Parse(remainingArgs))
		{
			parser.PrintUsage();
			return -1;
		}

		// Validate template source and output destination (job files carry their own)
		if (options.JobPath == null)
		{
			string? validationError = ValidateOptions(options);
			if (validationError != null)
			{
				Clap.Parser.PrintError($"Error: {validationError}.");
				parser.PrintUsage();
				return -1;
			}
		}

		// Prepare and run job
		try
		{
			Job? job = (options.JobPath != null) ? Job.LoadFromFile(options.JobPath) : new Job(options.TemplatePath, options.OutputPath, options.ModelPath, options.InlineTemplate, options.OutputToStdout);
			if(job == null)
			{
				Console.Error.WriteLine("Error: Unable to load job.");
				return -1;
			}
			JobRunner.Run(job, tokens);
			return 0;
		}
		catch(Exception e)
		{
			Console.Error.WriteLine($"Error: {e.Message}");
			return -1;
		}
	}

	private static string? ValidateOptions(CommandLineOptions options)
	{
		bool hasTemplate = !string.IsNullOrEmpty(options.TemplatePath);
		bool hasInline = !string.IsNullOrEmpty(options.InlineTemplate);
		bool hasOutput = !string.IsNullOrEmpty(options.OutputPath);
		if (hasTemplate && hasInline)
		{
			return "options --template and --inline cannot be combined";
		}
		if (!hasTemplate && !hasInline)
		{
			return "either --template or --inline must be provided";
		}
		if (hasOutput && options.OutputToStdout)
		{
			return "options --output and --stdout cannot be combined";
		}
		if (!hasOutput && !options.OutputToStdout)
		{
			return "either --output or --stdout must be provided";
		}
		return null;
	}

	private static bool TryExtractTokens(string[] args, Dictionary<string, string> tokens, out string[] remainingArgs)
	{
		List<string> remaining = [];
		for (int i = 0; i < args.Length; i++)
		{
			if (args[i] != "--token")
			{
				remaining.Add(args[i]);
				continue;
			}
			if (i + 1 >= args.Length || args[i + 1].StartsWith('-'))
			{
				Clap.Parser.PrintError("Error: option --token needs a value.");
				remainingArgs = [];
				return false;
			}
			string pair = args[++i];
			int separatorIndex = pair.IndexOf('=');
			if (separatorIndex < 1)
			{
				Clap.Parser.PrintError($"Error: --token value '{pair}' must be in the form name=value.");
				remainingArgs = [];
				return false;
			}
			tokens[pair[..separatorIndex]] = pair[(separatorIndex + 1)..];
		}
		remainingArgs = [.. remaining];
		return true;
	}
}