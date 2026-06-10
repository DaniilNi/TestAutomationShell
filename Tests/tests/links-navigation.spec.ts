import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Links validation', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const links = page.locator('a'); // Все ссылки на странице

  const count = await links.count(); // Счётчик ссылок

  console.log(`Links found: ${count}`); // Вывод количества ссылок

  for (let i = 0; i < count; i++) { // Цикл обработки ссылок  

    const link = links.nth(i); // Получение индекса ссылки

    const href =
      await link.getAttribute('href'); // Получение значения "href" ссылки

    if (!href) { // если href нет
      continue; // Перейти к следующей ссылок
    }

    if (
      href.startsWith('mailto:') ||
      href.startsWith('tel:')
      // Если href является почтовой или телефонной
    ) {
      continue; // Перейти к следующей ссылок
    }

    const response =
      await page.goto(href); // Переход по ссылке и получение ответа

    expect(response?.status())
      .toBeLessThan(400); // Проверка статуса ссылки на наличие ошибок(>400)

    expect(page.url())
      .not.toContain('404'); // Проверка, что страница существует

    console.log(`Link ${href} passed`); // "Ссылка прошла проверку!"
  }
});
