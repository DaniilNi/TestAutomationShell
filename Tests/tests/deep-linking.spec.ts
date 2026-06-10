import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Deep linking', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const links = page.locator('a'); // Все "a" ссылки на странице

  const count = await links.count(); // Подсчёт ссылок

  console.log(`Links found: ${count}`); // Вывод количества ссылок

  for (let i = 0; i < count; i++) { // Обработка собранных ссылок

    const link = links.nth(i); // Получение индексов ссылок

    const href =
      await link.getAttribute('href'); // Получить значение аттрибута "href" ссылки

    if (
      !href ||
      href.startsWith('#') ||
      href.startsWith('http')
      // Если href не начинается с "#" или "http"
    ) {
      continue; // Перейти к следующему элементу  
    }

    const deepUrl =
      new URL(href, TARGET_URL).toString(); // Собирает url: "https://TARGET_URL/href" 

    const response =
      await page.goto(deepUrl); // Перезод по собранному url и получение ответа

    expect(response?.status())
      .toBeLessThan(400); // Проверка что ответ не имеет клиентских и серверных ошибок (>400)

    expect(page.url())
      .toContain(href); // Проверка, что url содержит "href"

    console.log(
      `Deep link passed: ${deepUrl}`
    ); // "Ссылка прошла проверку!"
  }
});
