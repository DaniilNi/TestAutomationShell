import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Page loads successfully', async ({ page }) => {

  const response = await page.goto(TARGET_URL); // Переход на страницу

  expect(response?.status()).toBeLessThan(400); // Проверка статуса на наличие ошибок

  await expect(page.locator('body')).toBeVisible(); // Проверка видимости тела
});
    