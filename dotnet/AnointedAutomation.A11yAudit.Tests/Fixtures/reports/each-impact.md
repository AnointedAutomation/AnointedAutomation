# Accessibility report

Site: https://example.com/
Checked on: 2026-12-10

## What we found

Your site has 4 problems that make it hard for some visitors to use; 2 are urgent.

## How much it matters

- Urgent: 1
- Important: 1
- Should fix: 1
- Nice to fix: 1

## Fix these first

1. **This photo has no description.** 1 place. In your page editor, click the photo, open its settings and type a short description in the Alt text box.
2. **A form field has no label.** 1 place. In your page editor, open the form field and add a label that says what to enter.
3. **The headings jump a level, for example from Heading 2 to Heading 4.** 1 place. In your page editor, change the level so each heading is one step below the one above it.
4. **A link inside a sentence looks like the text around it.** 1 place. In your page editor, underline the link or put it on its own line.

## Page by page

### https://example.com/

- This photo has no description.
  Find this on the page: \<img src="team.jpg"\>
  Who it affects: A person using a screen reader hears only "image", so they miss what the photo shows.
  How to fix: In your page editor, click the photo, open its settings and type a short description in the Alt text box.
  For your developer: img-alt, html \> body \> main \> img:nth-of-type(1)

- A form field has no label.
  Find this on the page: \<input type="email" name="email"\>
  Who it affects: A person using a screen reader cannot tell what to type in this field.
  How to fix: In your page editor, open the form field and add a label that says what to enter.
  For your developer: form-label, html \> body \> main \> form:nth-of-type(1) \> input:nth-of-type(1)

- The headings jump a level, for example from Heading 2 to Heading 4.
  Find this on the page: \<h4\>Directions\</h4\>
  Who it affects: A person who moves by heading hears a list with gaps, so the page is hard to follow.
  How to fix: In your page editor, change the level so each heading is one step below the one above it.
  For your developer: heading-order, html \> body \> main \> h4:nth-of-type(1)

- A link inside a sentence looks like the text around it.
  Find this on the page: \<a href="/give"\>Give\</a\>
  Who it affects: A person with low vision may not see that it is a link.
  How to fix: In your page editor, underline the link or put it on its own line.
  For your developer: link-in-text-block, html \> body \> main \> p:nth-of-type(2) \> a:nth-of-type(1)

## Pages with no problems

No problems found on: https://example.com/about.

## What this tool cannot check

- Colors and contrast: we cannot see the page, so a person must check each text color against its background.
- Keyboard use: we cannot send key presses, so a person must tab through each page.
- Focus and motion: a browser is needed to see where the focus goes and how things move.
- Video and audio: a person must check the captions and the transcripts.
