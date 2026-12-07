# Document Classifier

Classifies documents uploaded to a medical training application portal —
national IDs, academic certificates, and out-of-scope uploads — using
Claude's vision API from .NET, with a confidence signal that routes
uncertain cases to human review.

## The problem

Applicants to postgraduate medical training programs upload identity and
academic documents. Staff open each file to confirm it is the right
document type before review begins. Most of that effort goes to uploads
that are obviously correct, or obviously wrong — a certificate in the ID
slot, a screenshot, a photo of something unrelated.

This triages those uploads so reviewers spend their time on the cases that
actually need judgment.

## What it does

Takes an image, returns:

```json
{
  "classification": "national_id | university_certificate | other",
  "confidence": "high | low",
  "reason": "one sentence citing what was seen"
}
```

High confidence pre-fills the reviewer's form. Low confidence routes to a
human before anything downstream uses the result.

## Results

**11/11 correct on an 11-document test set.** 1 of 11 returned low
confidence — on the single genuinely ambiguous case.

| Category | Files | Correct |
| --- | --- | --- |
| national_id | 5 | 5 |
| university_certificate | 3 | 3 |
| other | 3 | 3 |

Model: `claude-sonnet-5-5`.

The test set deliberately includes out-of-domain images, a foreign-issued
national ID, and a low-quality screenshot of an ID embedded in a
presentation slide.

## What measurement revealed

The first run scored 7/9. Both failures turned out to be **mislabelled
test data, not model errors**:

- An Algerian national ID was labelled `national_id`. The specification
  scopes that category to Saudi documents, so `other` was correct.
- A tutorial slide containing a blurred Iqama image was labelled
  `national_id`. It is a screenshot of instructional material, not a
  submitted identity document.

The `reason` field is what made this visible. The score alone would have
prompted prompt-tuning against a classifier that was already right.

It also surfaced a specification question that belongs to the business
rather than to engineering: **are identity documents issued by other
countries acceptable?** The current prompt says no. That is a decision to
confirm, not to infer.

## Design decisions

**An explicit `other` category.** Without an escape hatch the model is
forced to pick a valid type for every input, and will do so confidently
for a photograph of a cow.

**A confidence signal, not just a label.** The value here is not replacing
the reviewer — it is removing the obvious cases so the reviewer's
attention goes to the ambiguous ones. Without confidence there is no safe
way to automate anything.

**A one-sentence reason on every result.** Needed for debugging, and for
explaining a decision to an applicant who disputes it.

**Classification, not verification.** The model reads what a document
says. It cannot establish that the document is authentic. That distinction
matters in a regulated context and is reflected in how this is described.

## Limitations

- The test set is small (11 documents) and contains few hard
  discriminations. Not yet tested: transcripts versus degree certificates,
  rotated or cropped images, PDFs, additional official document types.
- No systematic comparison of accuracy on Arabic versus English documents.
- Not tested against adversarial or deliberately altered documents.

## Running it

```bash
setx ANTHROPIC_API_KEY "sk-ant-..."
dotnet run
```

Test documents live in `test-docs/<expected-category>/`. The folder name is
the expected label, so adding a test case means dropping a file into a
folder.

**`test-docs/` is excluded from version control**, since the documents used
during development were real identity documents. Supply your own.

## Next

- [ ] Expand the test set with harder cases
- [ ] Compare accuracy and cost against `claude-haiku-5-5`
- [ ] Field extraction, not just classification
- [ ] PDF support