import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test.use({
  viewport: {
    width: 375,
    height: 812
  }
});

test('Responsive layout works', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  await expect(page.locator('body')).toBeVisible(); // Проверка видимости body
});
