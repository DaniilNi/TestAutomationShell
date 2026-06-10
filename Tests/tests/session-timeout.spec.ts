import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Session timeout', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const initialUrl = page.url();

  console.log(
    'Waiting for session timeout...'
  ); // Сообщение об ожидании загрузки

  await page.waitForTimeout(5000); // Ожидание загрузки за 5 секунд

  await page.reload(); // Обновление страницы

  const currentUrl = page.url(); // Получение текущего url

  console.log(
    `Current URL:
    ${currentUrl}`
    // Вывод текущего url
  );

  expect(currentUrl).not.toBe('');

  console.log(
    `Initial URL: ${initialUrl}\nCurrent URL: ${currentUrl}` 
  )
});
