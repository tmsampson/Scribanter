using System.Dynamic;
using Newtonsoft.Json;
using Scriban;
using Scriban.Runtime;

namespace Scribanter.Core;

public class JobRunner
{
	public static void Run(Job job, IReadOnlyDictionary<string, string>? tokens = null)
	{
		// Create the job
		TemplateContext jobContext = new();
		TemplateLoader templateLoader = new();
		jobContext.TemplateLoader = templateLoader;

		// Determine root directory
		string rootDirectory = job.LoadDirectory ?? Directory.GetCurrentDirectory();

		// Process each task...
		foreach (Job.Task task in job.Tasks)
		{
			// Push task model (file values first, then tokens, so tokens take precedence)
			ScriptObject? taskModel = null;
			if(task.ModelPath != null)
			{
				string taskModelPath = ResolvePath(task.ModelPath, rootDirectory);
				taskModel = LoadModel(taskModelPath);
			}
			if(tokens != null && tokens.Count > 0)
			{
				taskModel ??= [];
				foreach (var token in tokens)
				{
					taskModel[token.Key] = token.Value;
				}
			}
			if(taskModel != null)
			{
				// Make accessible via model. prefix
				jobContext.PushGlobal(new ScriptObject { ["model"] = taskModel });
			}

			// Establish template and output directories
			string templateDirectory = string.IsNullOrEmpty(task.TemplateDirectory)? rootDirectory : ResolvePath(task.TemplateDirectory, rootDirectory);
			string outputDirectory = string.IsNullOrEmpty(task.OutputDirectory)? rootDirectory : ResolvePath(task.OutputDirectory, rootDirectory);

			// Render each item in the task
			foreach (Job.Task.Item item in task.Items)
			{
				// Route progress messages to stderr when rendered output is going to stdout
				TextWriter progress = item.OutputToStdout ? Console.Error : Console.Out;

				// Load template
				string templateContent;
				string itemTemplatePath = string.Empty;
				if (item.InlineTemplate != null)
				{
					// Includes within inline templates resolve relative to the template directory
					templateLoader.BaseDirectory = templateDirectory;
					templateContent = item.InlineTemplate;
				}
				else
				{
					itemTemplatePath = ResolvePath(item.TemplatePath, templateDirectory);
					templateLoader.BaseDirectory = Path.GetDirectoryName(itemTemplatePath) ?? "templates";
					templateContent = File.ReadAllText(itemTemplatePath);
				}
				Template template = Template.Parse(templateContent);

				// Push item model
				ScriptObject itemModel = [];
				itemModel.Add("TEMPLATE_PATH", itemTemplatePath);
				itemModel.Add("TEMPLATE_FILENAME", Path.GetFileName(itemTemplatePath));
				itemModel.Add("TEMPLATE_NAME", Path.GetFileNameWithoutExtension(itemTemplatePath));
				jobContext.PushGlobal(itemModel);

				// Render template
				progress.WriteLine((item.InlineTemplate != null) ? "Rendering inline template" : $"Rendering {itemTemplatePath}");
				string result = template.Render(jobContext);

				// Write output
				if (item.OutputToStdout)
				{
					Console.Out.Write(result);
				}
				else
				{
					// Ensure the output directory exists
					string itemOutputPath = ResolvePath(item.OutputPath, outputDirectory);
					string outputDir = Path.GetDirectoryName(itemOutputPath) ?? "output";
					Directory.CreateDirectory(outputDir);
					progress.WriteLine($"Outputting {itemOutputPath}");
					File.WriteAllText(itemOutputPath, result);
				}

				// Pop item model
				jobContext.PopGlobal();
			}

			// Pop task model
			if(taskModel != null)
			{
				jobContext.PopGlobal();
			}
		}
	}

	private static string ResolvePath(string path, string rootDirectory)
	{
		return Path.IsPathRooted(path)? path : Path.Combine(rootDirectory, path);
	}

	private static ScriptObject LoadModel(string modelPath)
	{
		// Read and parse the JSON file
		string modelJsonText = File.ReadAllText(modelPath);
		var modelJson = JsonConvert.DeserializeObject<ExpandoObject>(modelJsonText) ?? throw new Exception("Failed to parse JSON model");

		// Load JSON data into script object
		ScriptObject model = [];
		foreach (var item in modelJson)
		{
			model.Add(item.Key, item.Value);
		}
		return model;
	}
}