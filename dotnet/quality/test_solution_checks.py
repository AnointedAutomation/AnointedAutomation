"""Run after building the solution tool in Release. Requires Python 3 and the .NET 10 SDK."""
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


DOTNET = Path(__file__).resolve().parents[1]
TOOL = Path("AnointedAutomation.SolutionChecks/bin/Release/net10.0")
PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup>
    <Compile Include="../Shared.cs" Link="Shared.cs" />
    <Compile Remove="Excluded.cs" />
  </ItemGroup>
</Project>"""
BODY = """public int Compute(int start) {
    int result = start + 10;
    for (int index = 0; index < 100; index++) {
        result += index * start;
        if (result > 500) result -= 2;
    }
    result = result * 5 - start;
    return result + start * 3;
}"""


class SolutionChecks(unittest.TestCase):
    def run_build(self):
        return subprocess.run(
            ["dotnet", "build", "Test.slnx", "-c", "Release", "-m:1", "--nologo"],
            cwd=self.root, capture_output=True, text=True, timeout=120, check=False,
        )

    def test_solution_gate(self):
        with tempfile.TemporaryDirectory(prefix="AA solution ") as temp:
            self.root = root = Path(temp)
            shutil.copytree(DOTNET / TOOL, root / TOOL)
            shutil.copy(DOTNET / "Directory.Solution.targets", root)
            (root / "quality").mkdir()
            baseline = root / "quality/solution-duplicates.txt"
            baseline.touch()
            (root / "Test.slnx").write_text(
                '<Solution><Project Path="A/A.csproj"/><Project Path="B/B.csproj"/></Solution>')
            (root / "Shared.cs").write_text("class Shared {" + BODY.replace("500", "600") + "}")
            for name in "AB":
                folder = root / name
                folder.mkdir()
                (folder / (name + ".csproj")).write_text(PROJECT)
                (folder / "Excluded.cs").write_text("class Excluded {" + BODY + "}")
                (folder / "Generated.g.cs").write_text("class Generated {" + BODY + "}")
            (root / "A/First.cs").write_text("class First {" + BODY + "}")
            other = root / "B/Other.cs"
            renamed = BODY.replace("Compute", "Calculate").replace("start", "input").replace("result", "sum")
            other.write_text("class Other {\n" + renamed.replace("500", "501") + "}")
            clean = self.run_build()
            self.assertEqual(clean.returncode, 0, clean.stdout + clean.stderr)
            self.assertEqual(clean.stdout.count("AA solution checks:"), 1, clean.stdout)
            other.write_text("class Other {\n/* copy */ " + renamed + "}")
            duplicate = self.run_build()
            self.assertNotEqual(duplicate.returncode, 0, duplicate.stdout)
            for expected in ("error AA0020", "First.cs(1)", "Other.cs(2)"):
                self.assertIn(expected, duplicate.stdout)
            exe = root / TOOL / "AnointedAutomation.SolutionChecks.dll"
            result = subprocess.run(["dotnet", exe, "Test.slnx", "Release"], cwd=root,
                                    capture_output=True, text=True, check=False, timeout=60)
            self.assertEqual(result.returncode, 1, result.stderr)
            baseline.write_text(result.stdout)
            accepted = self.run_build()
            self.assertEqual(accepted.returncode, 0, accepted.stdout)
            other.write_text(other.read_text() + "\nenum Colors { Red, Blue }")
            with (root / "A/First.cs").open("a") as source:
                source.write("\nenum Colors { Red, Blue }")
            for folder in ("A", "B"):
                (root / folder / "Constants.cs").write_text(
                    "class " + folder + "Options { public const int MaxRequests = 32; }")
            more = self.run_build()
            self.assertNotEqual(more.returncode, 0)
            self.assertIn("error AA0020: Colors", more.stdout)
            self.assertIn("error AA0020: MaxRequests", more.stdout)
            self.assertNotIn("error AA0020: Calculate", more.stdout)


if __name__ == "__main__":
    unittest.main()
