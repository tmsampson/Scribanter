using Xunit;

namespace Scribanter.Test.Tests;

public class Tokens : TestBase
{
	[Fact]
	public void TokensOnly()
	{
		const string outputPath = "Src/Scribanter.Test/Output/Tokens/TokensOnly.txt";
		RunScriban(expectedExitCode: 0,
		[
			"--template", "Src/Scribanter.Test/Resources/Tokens/PrintGreeting.scriban",
			"--output", outputPath,
			"--token", "greeting=Hello",
			"--token", "name=World",
		]);
		Assert.Equal("Hello, World!", File.ReadAllText(outputPath));
	}

	[Fact]
	public void TokensOverrideModel()
	{
		const string outputPath = "Src/Scribanter.Test/Output/Tokens/TokensOverrideModel.txt";
		RunScriban(expectedExitCode: 0,
		[
			"--model", "Src/Scribanter.Test/Resources/Tokens/Greeting.json",
			"--template", "Src/Scribanter.Test/Resources/Tokens/PrintGreeting.scriban",
			"--output", outputPath,
			"--token", "name=Override",
		]);
		Assert.Equal("Hello, Override!", File.ReadAllText(outputPath));
	}

	[Fact]
	public void FailMissingValue()
	{
		RunScriban(expectedExitCode: -1,
		[
			"--template", "Src/Scribanter.Test/Resources/Tokens/PrintGreeting.scriban",
			"--output", "Src/Scribanter.Test/Output/Tokens/FailMissingValue.txt",
			"--token",
		]);
	}

	[Fact]
	public void FailMalformedValue()
	{
		RunScriban(expectedExitCode: -1,
		[
			"--template", "Src/Scribanter.Test/Resources/Tokens/PrintGreeting.scriban",
			"--output", "Src/Scribanter.Test/Output/Tokens/FailMalformedValue.txt",
			"--token", "no-equals-sign",
		]);
	}
}
