# Looking a product up

## What you can ask

- **A barcode**, also one that starts with zeros. A mistyped one is refused, so it
  costs no search. A barcode scanner works as a keyboard: scan, and the answer
  comes; the next scan replaces it.
- **A type number**, as on the box or the label of the device.
- **A name**. The more precise, the better: "Contoso Book 17" may fit ten
  versions.

Choose the [product type](product-types.md) when you know it. Without it,
CretProduct first finds out what the product is and then asks for its attributes,
which takes longer. Your choice is remembered, and also filters the list of known
products.

## How certain it is

The whole answer has a status:

| Status | Meaning |
| --- | --- |
| Found | The exact code stands on a page, and most values stand on two sites or more |
| Uncertain | Something is in doubt. The reason stands beside it |
| Not found | No page shows this product. Asked again within a week, that answer comes from storage |
| Failed | The provider did not answer. What was stored stays |

An answer is uncertain when the code was not seen on a page, when most values come
from one site, or when the question fits several versions.

Every value has its own certainty, with the numbers of the pages that state it:

| Certainty | Meaning |
| --- | --- |
| Confirmed | Two sites or more, the maker among them or more than any other value |
| One source | One site states it, and none contradicts it |
| Disputed | Sites contradict each other |
| By hand | You chose or entered it |

What is not found stays empty. CretProduct never fills in a guess.

## When something is in doubt

**The question fits several versions.** They are listed under *Which one is it?*,
each with its code. Press the right one: it becomes a product of its own. The
question itself stays uncertain, because the next time it can be another version.

**Pages disagree on a value.** What the others say stands below it. Press that
value to take it over, or **Keep** to confirm the one that is shown.

**The value is wrong everywhere.** Press the pencil and enter the right one. It is
checked against the form of the attribute: a weight has to be a weight.

**The picture is not the right one.** Press another one, or **Another picture** and
paste the address of a picture or of a page that shows it.

What you choose by hand stays, also when you look the product up again, until you
undo it.

## Look up again

**Look up again** asks the provider anew, for a product that changed or an answer
that was thin. When that fails, the stored answer stays.

## Compare

**Compare** puts up to four products side by side, with a line per attribute.
**Only differences** leaves out the lines that are equal. An unknown value does not
count as a difference.
