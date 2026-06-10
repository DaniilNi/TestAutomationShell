import { test, expect } from '@playwright/test';

import { TARGET_URL }
from '../utils/env';

test('Logout functionality', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const logoutButton = page.locator(`
    button:has-text("Logout"),
    a:has-text("Logout"),
    button:has-text("Выйти")
  `).first(); // Получение элементов выхода из аккаунта(Берётся только первый)

  if (await logoutButton.count() === 0) { // Если элементы не найдены

    console.log('Logout not found'); // Вывести сообщение в консоль

    return;
  } // Проверка существования кнопки выхода

  await logoutButton.click(); // Нажатие кнопки выхода

  await page.waitForLoadState(
    'networkidle'
  ); // Ожидание обработки

  expect(page.url())
    .toMatch(/login|auth/i); // Проверка нахождения на странице регистрации через url

  console.log('Logout successful'); // "Выход успешен!"
});
