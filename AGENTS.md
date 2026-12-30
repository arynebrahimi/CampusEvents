# CampusEvents
C# 7.3, .NET Framework 4.8, Web Forms, EF 6.5.1, SQL Server.
Domain holds portable entities and enums. Application owns R1–R7, policies,
validation, projections, and transaction boundaries via IStore. Infrastructure
alone implements database access and password hashing. Keep EF references
out of Domain and Application. Web composes adapters, validates the session
and CSRF token, binds inputs and renders encoded DTOs. Never query EF or
make authorization decisions in markup. Re-read roles inside every command.
Use UTC and PascalCase. Keep the aggregate write lock through SaveChanges.
Never log passwords, tokens or connection strings. Use UTF-8 BOM for ASPX
and C# files. Test every business rule, ownership and concurrent updates.
Run tests as in README, including SQL and the browser flow on Windows.
Record actual prompts and checks in PROMPTS.md. No fabricated test results.
