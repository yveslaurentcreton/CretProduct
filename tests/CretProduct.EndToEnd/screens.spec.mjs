import { expect, test } from '@playwright/test';

// One visitor goes through every screen, so the steps build on each other. The stand-in provider answers.
test.describe.configure({ mode: 'serial' });

/** @type {import('@playwright/test').Page} */
let page;
const errors = [];

test.beforeAll(async ({ browser }) => {
  page = await browser.newPage();
  page.on('pageerror', (error) => errors.push(String(error)));
});

test.afterAll(async () => {
  await page.close();
});

const row = (name) => page.getByRole('row', { name });
const heading = (name) => page.getByRole('heading', { name });

async function ask(question) {
  await page.getByRole('link', { name: 'Look up' }).click();
  await page.getByRole('searchbox').fill(question);
  await page.keyboard.press('Enter');
}

test('the start page asks for a provider', async () => {
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a provider' }).click();
  await page.getByRole('button', { name: 'Add a provider' }).click();
  await page.getByLabel('Name').fill('Stand-in');
  await page.getByLabel('Address').fill('http://provider:18099/v1');
  await page.getByLabel('Model').fill('stand-in-1');
  await page.getByLabel('Key', { exact: true }).fill('sk-local');
  await page.getByRole('button', { name: 'Save' }).click();
  await expect(page.getByText('Key stored')).toBeVisible();
});

test('a provider is tested, and asks for its key again when its address changes', async () => {
  await page.getByRole('button', { name: 'Test', exact: true }).click();
  await expect(page.getByText(/Works · \d+ s/)).toBeVisible();
  await page.getByRole('button', { name: 'Change' }).click();
  const key = page.getByLabel('Key', { exact: true });
  await expect(key).toHaveAttribute('placeholder', 'Stored');
  await page.getByLabel('Address').fill('http://elsewhere:18099/v1');
  await expect(key).toHaveAttribute('required', '');
  await page.getByRole('button', { name: 'Cancel' }).click();
});

test('a mistyped barcode is refused', async () => {
  await ask('9520000123456');
  await expect(page.getByText('The check digit of this barcode is wrong.')).toBeVisible();
});

test('a lookup shows its progress and then the product', async () => {
  await ask('9520000123451');
  await expect(page.getByText('Read the pages')).toBeVisible();
  await expect(heading('Contoso Book 17')).toBeVisible({ timeout: 15_000 });
  await expect(row(/^Screen size 17\.3 inch Confirmed/)).toBeVisible();
});

test('a value is corrected, a wrong one is refused, and the correction can be removed', async () => {
  const edit = async (value) => {
    await row(/^Memory \d/).hover();
    await page.getByRole('button', { name: 'Correct Memory', exact: true }).click();
    await page.getByRole('spinbutton', { name: 'Memory' }).fill(value);
    await page.keyboard.press('Enter');
  };
  await edit('32');
  await expect(row(/^Memory 32 GB.*16 GB.*By hand/)).toBeVisible();
  await edit('99999');
  await expect(page.getByText('This is not a value of this attribute.')).toBeVisible();
  await page.getByRole('button', { name: 'Remove correction' }).click();
  await expect(row(/^Memory 16 GB Confirmed/)).toBeVisible();
});

test('what another page says is taken over with one click, and undone', async () => {
  await row(/^Bluetooth 4\.2/).getByRole('button', { name: '5.3' }).click();
  await expect(row(/^Bluetooth 5\.3.*4\.2.*By hand/)).toBeVisible();
  await page.getByRole('button', { name: 'Undo Bluetooth' }).click();
  await expect(row(/^Bluetooth 4\.2.*5\.3.*Confirmed/)).toBeVisible();
});

test('a disputed value is kept', async () => {
  await page.getByRole('button', { name: /^Keep .* for USB-C ports/ }).click();
  await expect(row(/^USB-C ports 1.*By hand/)).toBeVisible();
});

test('the document behind the result is shown', async () => {
  await page.getByRole('button', { name: 'JSON' }).click();
  await expect(page.getByText('"certainty": "corrected"')).toBeVisible();
});

test('a known product comes from storage', async () => {
  await ask('cb17-512');
  await expect(page.getByText('from storage')).toBeVisible();
});

test('two products are compared line by line', async () => {
  await ask('9520000999995');
  await expect(heading('Contoso Slate 14 Pro')).toBeVisible({ timeout: 15_000 });
  await page.getByRole('link', { name: 'Compare' }).last().click();
  await page.getByRole('combobox', { name: 'Add a product' }).selectOption({ label: 'Contoso Book 17 · CB17-512' });
  await expect(page.getByRole('columnheader', { name: /Contoso Book 17/ })).toBeVisible();
  await expect(row(/^Ethernet ports/)).toBeVisible();
  await page.getByLabel('Only differences').check();
  await expect(row(/^Ethernet ports/)).toBeHidden();
  await expect(row(/^Memory \d/)).toBeVisible();
});

test('a game is named by its title and platform, and its versions are there to choose from', async () => {
  await page.getByRole('link', { name: 'Look up' }).click();
  await page.getByLabel('Product type').selectOption({ label: 'Video game' });
  await ask('9520000555559');
  await expect(heading('Sky Harbour (PlayStation 2)')).toBeVisible({ timeout: 15_000 });
  await expect(row(/^Release date 2 May 2003 Confirmed/)).toBeVisible();
  await expect(page.getByText('Fits several versions')).toBeVisible();
  await page.getByRole('button', { name: /French/ }).click();
  await expect(page.getByText('SLES-99002')).toBeVisible({ timeout: 15_000 });
  await expect(page.getByText('Which one is it?')).toBeHidden();
});

test('the list shows the products of the chosen type', async () => {
  await page.getByRole('link', { name: 'Look up' }).click();
  await expect(page.getByRole('link', { name: /Sky Harbour/ }).first()).toBeVisible();
  await expect(page.getByRole('link', { name: /Contoso Book 17/ })).toBeHidden();
  await page.getByLabel('Product type').selectOption('');
  await expect(page.getByRole('link', { name: /Contoso Book 17/ })).toBeVisible();
});

test('an unknown product is not found', async () => {
  await ask('Nonsense 1');
  await expect(page.getByText('Not found')).toBeVisible({ timeout: 15_000 });
});

test('the attributes of a product type are listed', async () => {
  await page.getByRole('link', { name: 'Product types' }).click();
  await page.getByRole('link', { name: /Monitor/ }).click();
  await expect(page.getByText('vesaMount')).toBeVisible();
  expect(errors).toEqual([]);
});
