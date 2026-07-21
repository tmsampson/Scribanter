using System.Text;
using Xunit;

// Tests swap process-wide globals (Console.Out/Error, CurrentDirectory), so classes must not run in parallel
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Scribanter.Test;

public class TestBase
{
	public TestBase()
	{
		// IMPORTANT: Set current directory to project root so that tests can locate and output files correctly
		Environment.CurrentDirectory = GetProjectRoot();
	}

	public static string GetProjectRoot()
	{
		var currentDirectory = Directory.GetCurrentDirectory();
		while (currentDirectory != null)
		{
			if (Directory.Exists(Path.Combine(currentDirectory, ".vscode")))
			{
				return currentDirectory;
			}
			currentDirectory = Directory.GetParent(currentDirectory)?.FullName;
		}
		throw new InvalidOperationException("Project root with .vscode directory not found.");
	}

	public class NullTextWriter : TextWriter
	{
		public override Encoding Encoding => Encoding.UTF8;
		public override void Write(char value) { }
	}

	class OutputSupressor : IDisposable
	{
		private readonly TextWriter _originalConsoleOut;
		private readonly NullTextWriter _nullWriter = new();

		public OutputSupressor()
		{
			_originalConsoleOut = Console.Out;
			Console.SetOut(_nullWriter);
			Console.SetError(_nullWriter);
		}

		public void Dispose()
		{
			Console.SetOut(_originalConsoleOut);
			GC.SuppressFinalize(this);
		}
	}

	public void RunScriban(int expectedExitCode, string[] commandLineArgs)
	{
		using (SuppressOutput())
		{
			int exitCode = Program.Main(commandLineArgs);
			Assert.Equal(expectedExitCode, exitCode);
		}
	}

	public string RunScribanCaptureStdOut(int expectedExitCode, string[] commandLineArgs)
	{
		TextWriter originalOut = Console.Out;
		TextWriter originalError = Console.Error;
		StringWriter capturedOut = new();
		Console.SetOut(capturedOut);
		Console.SetError(new NullTextWriter());
		try
		{
			int exitCode = Program.Main(commandLineArgs);
			Assert.Equal(expectedExitCode, exitCode);
		}
		finally
		{
			Console.SetOut(originalOut);
			Console.SetError(originalError);
		}
		return capturedOut.ToString();
	}

	protected IDisposable SuppressOutput()
	{
		return new OutputSupressor();
	}
}