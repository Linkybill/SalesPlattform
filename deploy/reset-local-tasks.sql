-- One-off operator action AFTER deploying the new task-origin/import implementation.
-- Stop Sales workers/backend first and back up the tenant database with pg_dump.
-- Run with psql -v ON_ERROR_STOP=1 -v tenant_id=<tenant-uuid> -f reset-local-tasks.sql
-- No CRM requests. CRM records, imported activities, filters and mappings survive.
\set ON_ERROR_STOP on
BEGIN;
SELECT pg_advisory_xact_lock(hashtextextended('sales-task-planning:' || (:'tenant_id'::uuid)::text, 0));
-- Fail before deleting if the required new schema has not been installed.
SELECT "Origin", "SourceRuleDefinitionId" FROM sales_work_items LIMIT 0;
SELECT COUNT(*) AS tasks_to_delete FROM sales_work_items WHERE "TenantId" = :'tenant_id'::uuid;
DELETE FROM sales_notifications WHERE "TenantId" = :'tenant_id'::uuid AND "WorkItemId" IS NOT NULL;
DELETE FROM sales_task_assignments WHERE "TenantId" = :'tenant_id'::uuid;
DELETE FROM sales_rule_evaluations WHERE "TenantId" = :'tenant_id'::uuid AND "WorkItemId" IS NOT NULL;
UPDATE integration_entity_links SET "WorkItemId" = NULL, "LastOutboundTaskProjectionJson" = NULL
WHERE "TenantId" = :'tenant_id'::uuid AND "WorkItemId" IS NOT NULL;
-- Relations/events cascade from the work items. No external task is deleted.
DELETE FROM sales_work_items WHERE "TenantId" = :'tenant_id'::uuid;
UPDATE sales_ownership_reconciliation SET "CompletedRevision" = NULL, "CheckedAt" = NULL
WHERE "TenantId" = :'tenant_id'::uuid;
COMMIT;
-- Restart the new backend/workers and run CRM synchronization / worklist refresh.
-- Existing imported CRM activities are also projected, without waiting for CRM changes.
