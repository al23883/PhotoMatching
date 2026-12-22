# One-off SQL scripts

Put a `.sql` file here for a change the migrations don't make: fixing some rows, a lookup value, tidying data.
`New-Release.ps1` puts every file from here in the release package, and `Install-Release.ps1` runs each one
**once per database**, in name order, then records it in `dbo.__VeriwornScripts` so it never runs again.

- Name them so they sort in the order they must run: `0001-fix-kit-types.sql`, `0002-...`.
- Never change or rename a script once it has been installed anywhere: write a new one instead.
- Each script runs in one transaction: if any part fails, all of it is undone and the install stops.
- `GO` on a line of its own splits a script into batches, as in SQL Server Management Studio.
- Changes to tables and columns belong in an EF migration, not here.
