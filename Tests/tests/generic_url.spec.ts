import { test, expect } from '@playwright/test';

test('Check entered URL loads successfully', async ({ page }) => {
  const response = await page.goto('/'); // Переход на корневой URL сайта. Ожидание ответа
  
  expect(response?.ok()).toBeTruthy(); // Проверяет успешный HTTP-статус сервера

  await page.screenshot({ path: 'test-results/generic-url-screenshot.png', fullPage: true }); // Сохранение скриншота

  const title = await page.title(); // Получение заголовка страницы
  expect(title.length).toBeGreaterThan(0); // Проверка, что заголовок не пустой
});
