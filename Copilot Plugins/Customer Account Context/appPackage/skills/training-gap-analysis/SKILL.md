---
name: training-gap-analysis
description: Find where a customer's people lack the training they need - compare training records and certifications with the roles, products and features the account uses, and list who needs what. Use when someone asks whether an account's users are trained, which teams haven't completed training, how training relates to low adoption, or wants a training plan for a customer.
---

# Training gap analysis

This skill only reads. It has no connector of its own yet, so it uses what is available, in this order:

1. Tools from other installed plugins that return training or learning records for the account.
2. Files the user points to or attaches: enrollment, completion or certification exports.
3. Adoption data (see `account-adoption-analysis`) and the account's user list, when the user can provide them.

Name the sources you used. If there are no training records, say so, list what you need, and stop. Don't guess who is trained.

## Data you need

For each learner: name or ID, role or team, courses or certifications completed with dates, enrolled but not completed, and the current training catalog with which courses apply to which roles or products. Ask for what is missing.

## Steps

1. **Define the target.** Ask which roles need which courses, or use the catalog's role mapping if provided. If neither exists, say so and ask the user to supply the mapping.
2. **Match** learners against the target. Mark each course for each learner as Complete, In progress, Not started or Expired when expiry is recorded.
3. **Find the gaps:**
   - Roles or teams with the lowest completion.
   - Learners with a required course missing.
   - Courses started and not finished.
   - Certifications that have expired or will expire within 90 days.
4. **Relate to adoption** when adoption data is available. Show features or teams that have both low usage and low training completion, as a pattern, not as a cause.
5. **Report:**

| Section | Content |
|---|---|
| Summary | Completion overall and for the weakest group |
| Gap table | Team or role, learners, required course, complete, missing |
| Priority list | The 3 groups to train first and why |
| Expiring | Certifications at risk, with dates |
| Suggested plan | Course, audience, and a suggested timing |
| Data notes | Sources, dates and what was missing |

## Rules

- Don't name individual learners in a summary meant for the customer unless the user asks. Use counts by team.
- Say clearly that low training and low adoption appearing together doesn't prove one causes the other.
- Don't recommend a course that isn't in the catalog the user gave you.
- Offer `account-adoption-analysis` and `account-context-brief`.
