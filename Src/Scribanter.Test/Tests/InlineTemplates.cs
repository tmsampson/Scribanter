using Xunit;

namespace Scribanter.Test.Tests;

public class InlineTemplates : TestBase
{
	[Fact]
	public void InlineToFile()
	{
		const string outputPath = "Src/Scribanter.Test/Output/InlineTemplates/InlineToFile.txt";
		RunScriban(expectedExitCode: 0,
		[
			"--inline", "{{ model.greeting }}, {{ model.name }}!",
			"--output", outputPath,
			"--token", "greeting=Hello",
			"--token", "name=World",
		]);
		Assert.Equal("Hello, World!", File.ReadAllText(outputPath));
	}

	[Fact]
	public void InlineToStdOut()
	{
		string stdOut = RunScribanCaptureStdOut(expectedExitCode: 0,
		[
			"--inline", "{{ model.greeting }}, {{ model.name }}!",
			"--stdout",
			"--token", "greeting=Hello",
			"--token", "name=World",
		]);
		Assert.Equal("Hello, World!", stdOut);
	}

	[Fact]
	public void TemplateFileToStdOut()
	{
		string stdOut = RunScribanCaptureStdOut(expectedExitCode: 0,
		[
			"--template", "Src/Scribanter.Test/Resources/Tokens/PrintGreeting.scriban",
			"--stdout",
			"--token", "greeting=Hello",
			"--token", "name=World",
		]);
		Assert.Equal("Hello, World!", stdOut);
	}

	[Fact]
	public void FailTemplateAndInline()
	{
		RunScriban(expectedExitCode: -1,
		[
			"--template", "Src/Scribanter.Test/Resources/Tokens/PrintGreeting.scriban",
			"--inline", "{{ model.greeting }}",
			"--stdout",
		]);
	}

	[Fact]
	public void FailOutputAndStdOut()
	{
		RunScriban(expectedExitCode: -1,
		[
			"--inline", "{{ model.greeting }}",
			"--output", "Src/Scribanter.Test/Output/InlineTemplates/FailOutputAndStdOut.txt",
			"--stdout",
		]);
	}

	[Fact]
	public void FailNoOutputOrStdOut()
	{
		RunScriban(expectedExitCode: -1,
		[
			"--inline", "{{ model.greeting }}",
		]);
	}
}
