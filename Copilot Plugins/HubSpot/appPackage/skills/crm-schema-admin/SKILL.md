---
name: crm-schema-admin
description: Inspect and change the HubSpot data model through the MCP connector - custom properties, custom pipelines and stages, association labels, custom object types, object renames and activation of HubSpot-defined objects. Use when an admin asks to add a property, build a pipeline, define a custom object, label an association or rename an object.
---

# CRM schema administration

Apply `hubspot-access` and `hubspot-write-safety` first. These changes affect everyone in the account, so treat every write as higher-risk.

## Tools

| Need | Tool |
| --- | --- |
| See object types, pipelines, stages and access | `discover_hubspot_schema` |
| See existing properties | `search_properties`, `get_properties` |
| Add a custom property | `manage_custom_properties` |
| Create or edit a pipeline | `manage_custom_pipelines` |
| Create or edit an association label | `manage_association_labels` |
| Create or edit a custom object type | `manage_custom_object_types` |
| Rename a HubSpot-defined object or reset its name | `manage_object_type_renames` |
| Activate an eligible HubSpot-defined object | `manage_object_type_activations` |

## Steps

1. **Inspect first.** Check what exists. Search properties for a similar name or label, list the pipelines, and look for an existing label or object type. If something close exists, propose reusing it.
2. **Design the change.** Write it down: object, internal name, label, type, enumeration values, group, and for pipelines each stage in order with its closed won and closed lost flags. Follow the account's naming style, which you can see in existing properties.
3. **Check limits.** Free HubSpot tools can't create custom pipelines but can edit the default one. Some object types and features need specific subscriptions. If the tool refuses, report the reason.
4. **Preview and confirm.** Show the full definition. Call out that it is visible to every user and that a property's internal name and type can't easily be changed later. Get a separate yes.
5. **Write and verify.** Make the call, then re-read with `get_properties`, `discover_hubspot_schema` or the matching read.

## Don't

- Don't create a property that duplicates an existing one under a different name.
- Don't rename or activate an object type without the user naming it explicitly.
- Don't try to delete properties, pipelines or object types. The connector doesn't offer it. Point the user to HubSpot settings.
