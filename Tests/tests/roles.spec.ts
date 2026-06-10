import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Roles and permissions', async ({ page }) => {

  await page.goto(
    `${TARGET_URL}/admin`
  ); // Переход на страницу админа

  await page.waitForTimeout(2000); // Ожидание загрузки

  const bodyText =
    await page.locator('body')
      .innerText(); // Получение видимого текста в body страницы

  const restricted =
    /access denied|403|forbidden/i
      .test(bodyText); // Проверка наличия сообщений об отказе в доступе

  console.log(
    `Admin restriction: ${restricted}`
  ); // Сообщение о наличии/отсутствии ограничений доступа

  expect(restricted).toBeTruthy(); // Проверка, что сообщение найдено
});
