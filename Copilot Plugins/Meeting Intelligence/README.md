# Meeting Intelligence

Microsoft Copilot plugin that adds commitment tracking to what Copilot already knows from your meetings, email, chats and files in Microsoft 365. It doesn't repeat native meeting recaps. It adds structure: classification, owners and deadlines, reconciliation across meetings, verification against evidence, and risk reporting. The plugin has no connector of its own. It reads only what you can already access.

| Skill | What it does |
| --- | --- |
| `meeting-commitments` | Extracts commitments with class, direction, owner and deadline, and reconciles them across meetings so each has one current status. Holds the organization rules the other skills use |
| `commitment-verification` | Checks each commitment against email, chats, files, calendar and later meetings, and reports Verified, Verified late, Not verified, Contradicted or Cannot check, with the evidence |
| `meeting-risk-analysis` | Reports overdue commitments, unresolved issues raised more than once, slipping dates, missing owners and tone signals, with evidence and severity |

## Configure for your organization

The skills ship with default rules. Edit them to match how you work, then repackage:

| To change | Edit |
| --- | --- |
| What counts as a commitment, the classes, owner and deadline rules, status values and the report format | `Organization rules` in `appPackage/skills/meeting-commitments/SKILL.md` |
| What counts as evidence for each class | `Verification rules` in `appPackage/skills/commitment-verification/SKILL.md` |
| The risk signals and severity guidance | `appPackage/skills/meeting-risk-analysis/SKILL.md` |

The other two skills read the organization rules, so you change commitment handling in one place.

## Requirements

- Microsoft Copilot with access to your meetings, recaps and transcripts, email, Teams chats and files. Meetings without a recap or transcript can't contribute, and the skills say so.
- Users see only what their own Microsoft 365 access allows.

## Build and test

```powershell
wiqd auth login --interactive
wiqd plugin validate --mode source
wiqd plugin provision --env dev
wiqd plugin package --env dev          # only after provision
wiqd plugin validate --mode package --package-file appPackage/build/appPackage.dev.zip
wiqd plugin share --scope users --email <address>
```

Raise `version` in `appPackage/manifest.json` before you upload a rebuilt package. When the plugin is ready, ask your Microsoft 365 admin to review and assign it under **Microsoft 365 admin center > Agents > Tools**.

## Test it

- "List what we committed to in my meetings with Contoso over the last 30 days."
- "Compare the action items across the last four Fabrikam weekly calls."
- "Did we send the proposal we promised on Tuesday's call?"
- "What's at risk with Acme from the meetings in the last 60 days?"

## Troubleshooting

| Symptom | Likely cause and fix |
| --- | --- |
| Few or no commitments found | The meetings have no recap or transcript, or you can't access them. Turn on recording and transcription, or share the notes. |
| Everything is "Not verified" | The evidence is outside Microsoft 365, for example in a customer's system or on a call without a recap. The skill reports these as Cannot check or Not verified and names what it searched. |
| Commitments are missing owners | Nobody was named in the meeting. The skills mark the owner "unassigned" and don't pick one. |

## Known limits

- Commitment extraction depends on the quality of transcripts and recaps.
- Verification is a search for evidence, not proof. "Not verified" doesn't mean "not done".
- Replace the placeholder icons in `appPackage/color.png` (192x192) and `outline.png` (32x32) before you publish.
