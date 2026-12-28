# How an answer is made

An AI is good at finding pages and reading them, and bad at being right every time.
So CretProduct lets it search and report, and leaves every decision to code.

## The steps

1. **Read the question.** Digits with a valid check digit are a barcode; anything
   else is a type number or a name. A known product is answered from storage.
2. **Ask.** The provider finds out which product it is, and reports for each
   attribute which pages state which value. It gets a fixed form: it cannot add an
   attribute, a unit or a choice. When pages contradict each other it reports both.
3. **Check.** CretProduct opens the reported pages itself and looks for the exact
   code. It brings the values into one unit, so 17.3 inch and 43.9 cm are the same.
4. **Decide.** See below.
5. **Choose the picture.** For a device, the picture in the product data of a page
   that shows the exact code. For a game, film, album or book, a [cover that was looked
   at](video-games.md#covers).

Without a product type the second step takes two questions: first what the product is,
then its attributes.

## Which value wins

1. What the maker's page about exactly this product says.
2. Otherwise the value that most sites state. Two pages of one site count once.
3. At a tie, the maker's other pages, then pages that show the exact code, then a
   database before a shop.

A page that states two different values counts for neither. A page counts as the
maker's only when the name of the site is that of the brand. A less precise value does
not contradict a more precise one: "SSD" and "NVMe SSD" agree, and the more precise one
is shown once two sites state it.

What the other pages say stays visible, with links. Nothing is called confirmed on
the word of one site.

## What is stored

Not the answer, but the evidence: the pages, what each one states, and what you
decided by hand. The answer is made from it each time you open it.

Pictures are copied to your own server, for your own use. They stay the property of
their makers and publishers: ask them before you publish one.

## Its limits

- Many sites refuse a visit by a program. Then the provider's word counts, but only
  when two sites support it.
- Sites copy each other, so two sites can share one mistake.
- Which pages a model reads differs from time to time, and so do the edges of an
  answer.
