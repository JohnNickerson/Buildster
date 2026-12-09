# Buildster

Buildster is a command-line interface (CLI) application developed in C# and .NET designed to manage a personal software build pipeline. 

The application is targeted for use in Windows environments, with cross-platform capability on other operating systems dependent on .NET runtime compatibility.

## Dependencies
* **Data Management:** Utilizes Entity Framework Core to interact with an underlying SQLite database.
* **Git Interaction:** LibGit2Sharp.
* **Command Line:** CommandLineParser and Spectre.
* **Unit Tests:** xUnit.

## Version History
- 2026-07-29: Build 0.6.0.0
	- Migrate to Entity Framework.
- 2026-08-12: Build 0.6.1.0
	- Allow manual build date.
	- Tidy up project list.
	- Set company name when setting copyright.
	- Optimise environment paths pivot table construction.
- 2026-08-26: Build 0.6.2.0
	- Allow adding new builds as tracking data only.
- 2026-09-09: Build 0.6.3.0
	- Show recent Git history as pending build info.
- 2026-09-09: Build 0.6.3.1
	- Display columns correctly when no Git history is found.
- 2026-09-09: Build 0.6.3.2
	- Escape tags in Git history to avoid Spectre exception.
- 2026-09-17: Build 0.6.4.0
	- Add data-only flag to promote command.
- 2026-10-07: Build 0.6.4.1
	- Refactoring for testability.
- 2026-10-07: Build 0.6.4.2
	- Fix build search display.
- 2026-10-14: Build 0.6.5.0
	- Add LastPromoted date.
- 2026-10-21: Build 0.6.5.1
	- Set LastPromoted date for new builds.
- 2026-11-04: Build 0.6.5.2
	- Use correct company name string for SDK project files.
- 2026-12-09: Build 0.6.6.0
	- Automatically check in version number updates.
