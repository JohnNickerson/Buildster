using AssimilationSoftware.Buildster.Core;
using AssimilationSoftware.Buildster.Core.Interfaces;
using AssimilationSoftware.Buildster.Core.Model;
using Microsoft.EntityFrameworkCore;

namespace AssimilationSoftware.Buildster.Core.Controllers;

public class ProjectsController
{
    private DbContextOptions<BuildsContext> _contextOptions;
    private readonly IStatusWriter _statusWriter;
    private readonly ITableWriter _tableWriter;

    public ProjectsController(IStatusWriter statusWriter, ITableWriter tableWriter, DbContextOptions<BuildsContext>? dbContextOptions = null)
    {
        _statusWriter = statusWriter;
        _tableWriter = tableWriter;
        if (dbContextOptions == null)
        {
            _contextOptions = new DbContextOptionsBuilder<BuildsContext>()
            .UseSqlite("Data Source=Buildster.sqlite")
            .Options;
        }
        else
        {
            _contextOptions = dbContextOptions;
        }
    }

    public int Add(string name, string? description, string? sourceFolder)
    {
        using (var context = new BuildsContext(_contextOptions))
        {
            var project = new Project()
            {
                Name = name,
                Description = description
            };
            context.Projects.Add(project);
            if (sourceFolder is not null)
            {
                // Add the current computer, if required.
                var currentMachine = context.FindMachine(System.Environment.MachineName);
                if (currentMachine is null)
                {
                    currentMachine = new Machine() { Name = System.Environment.MachineName };
                    context.Machines.Add(currentMachine);
                }
                var projectPath = new ProjectPath()
                {
                    Path = sourceFolder,
                    Machine = currentMachine,
                    Project = project
                };
                context.ProjectPaths.Add(projectPath);
            }
            context.SaveChanges();
            List();
        }
        return 0;
    }

    public int Delete(string name)
    {
        using (var context = new BuildsContext(_contextOptions))
        {
            var project = context.FindProject(name);
            if (project is null)
            {
                _statusWriter.Write($"Cannot find project {name}");
                return 0;
            }
            context.Projects.Remove(project);
            context.Builds.RemoveRange(context.Builds.Where(b => b.ProjectId == project.ProjectId));
            context.ProjectPaths.RemoveRange(context.ProjectPaths.Where(pp => pp.ProjectId == project.ProjectId));
            context.Packages.RemoveRange(context.Packages.Where(p => p.ProjectId == project.ProjectId));
            context.EnvironmentPaths.RemoveRange(context.EnvironmentPaths.Where(ep => ep.ProjectId == project.ProjectId));
            context.SaveChanges();
            List();
        }
        return 0;
    }

    public int Update(string searchName, string? updatedName, string? updatedDescription, string? updatedSourcePath, string sourcePathMachine)
    {
        using (var context = new BuildsContext(_contextOptions))
        {
            var project = context.FindProject(searchName);
            if (project is null)
            {
                _statusWriter.Write($"Project not found: {searchName}");
                return 0;
            }
            if (!string.IsNullOrEmpty(updatedName))
            {
                project.Name = updatedName;
            }
            if (!string.IsNullOrEmpty(updatedDescription))
            {
                project.Description = updatedDescription;
            }
            if (!string.IsNullOrEmpty(updatedSourcePath))
            {
                var machine = context.FindMachine(sourcePathMachine);
                if (machine is null)
                {
                    _statusWriter.Write($"Could not find target machine: {sourcePathMachine}");
                    return 0;
                }
                // Update or add source path.
                context.UpdateProjectPath(project, machine, updatedSourcePath);
            }
            context.SaveChanges();
            List();
        }
        return 0;
    }

    public int List(bool verbose = false)
    {
        using (var context = new BuildsContext(_contextOptions))
        {
            string[] columns;
            if (verbose)
            {
                columns = ["Project", "Description", "Machine", "Path"];
            }
            else
            {
                columns = ["Project", "Path"];
            }
            List<TableRow> rows = [];
            bool firstRow = true;
            foreach (var proj in context.Projects.OrderBy(p => p.Name))
            {
                if (firstRow)
                {
                    firstRow = false;
                }
                else
                {
                    rows.Add(TableRow.Separator);
                }
                if (verbose)
                {
                    bool row1 = true;
                    foreach (var path in context.ProjectPaths.Include(pp => pp.Machine).Where(pp => pp.ProjectId == proj.ProjectId))
                    {
                        if (row1)
                        {
                            rows.Add(new TableRow(
                            [
                                new TableCell(proj.Name),
                                new TableCell(proj.Description ?? string.Empty),
                                new TableCell(path.Machine?.Name ?? string.Empty),
                                new TableCell(path.Path)
                            ]));
                            row1 = false;
                        }
                        else
                        {
                            rows.Add(new TableRow(
                            [
                                new TableCell(string.Empty),
                                new TableCell(string.Empty),
                                new TableCell(path.Machine?.Name ?? string.Empty),
                                new TableCell(path.Path)
                            ]));
                        }
                    }
                }
                else
                {
                    var path = context.FindProjectPath(proj, System.Environment.MachineName);
                    rows.Add(new TableRow([new TableCell(proj.Name), new TableCell(path?.Path ?? "(no path found)")]));
                }
            }
            _tableWriter.Write(new TableDescription(columns, rows));
        }
        return 0;
    }

    public int SetCopyright(string projectName, string companyName, string yearString)
    {
        using (var context = new BuildsContext(_contextOptions))
        {
            var project = context.FindProject(projectName);
            if (project is null)
            {
                _statusWriter.Write($"Project not found: {projectName}");
                return 0;
            }
            var path = context.FindProjectPath(project, System.Environment.MachineName);
            if (path is null)
            {
                _statusWriter.Write($"No source path found for project {projectName} on this machine.");
                return 0;
            }
            Core.Utils.VersionInfo.UpdateCopyright(path.Path, companyName, DateTime.Now.Year, _statusWriter);
            context.SaveChanges();
            List();
        }
        return 0;
    }

    public int GenerateBuildScript(string name)
    {
        using (var context = new BuildsContext(_contextOptions))
        {
            var project = context.FindProject(name);
            if (project == null)
            {
                _statusWriter.Write($"Project {name} not found");
                return 0;
            }
            var integration = context.FindEnvironmentPath(name, System.Environment.MachineName, "Integration");
            if (integration == null)
            {
                _statusWriter.Write($"Please configure a path for the Integration environment for this project first.");
                return 0;
            }
            foreach (var package in context.Packages.Where(p => p.ProjectId == project.ProjectId))
            {
                _statusWriter.Write($"cd {package.SourceFolder}");
                _statusWriter.Write($"dotnet {(package.IsNuGet ? "pack" : "publish")} -o {Path.Combine(integration.Path, package.DeployFolder)}");
                _statusWriter.Write("cd ..");
                _statusWriter.Write(string.Empty);
            }
        }
        return 0;
    }
}