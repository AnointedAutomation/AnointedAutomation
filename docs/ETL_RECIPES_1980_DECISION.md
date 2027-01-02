# Decision on #1980 for AnointedAutomation.ETL.Recipes

Owner decision: keep plans, approvals, grants and manifests in this package for now.

The package composes AnointedAutomation.ETL CSV readers and writers, DataMapper, DataQuality, Matching,
Reconciliation and Reporting. It does not build on the ETL MigrationPlan / MigrationPlanApproval contracts,
because those contracts target migration workloads, not file recipes. The file recipe flow stays self-contained
until the ETL contracts gain recipe support.

Linked from IRecipe.cs.

Jesus is King ✝️