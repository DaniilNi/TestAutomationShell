import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Breadcrumbs navigation', async ({ page }) => { 

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const breadcrumbs = page.locator(`
    nav[aria-label="breadcrumb"] a,
    .breadcrumb a,
    [class*="breadcrumb"] a
  `); // Все ссылки <a> внутри элементов навигации "breadcrumbs" на странице

  const count =
    await breadcrumbs.count(); // Подсчёт всех ссылок найденных локатором breadcrumbs

  console.log(
    `Breadcrumbs found: ${count}` // Вывод количества ссылок найденных локатором breadcrumbs
  );

  for (let i = 0; i < count; i++) { // Цикл обрабатывающий найденные ссылки

    const crumb =
      breadcrumbs.nth(i); // Получение индекса ссылки

    if (!(await crumb.isVisible())) { // Если ссылка не видима
      continue; // Перейти к следуйщей ссылке
    } // Проверка ссылки на видимость

    const href =
      await crumb.getAttribute('href'); // Получает значение атрибута ссылки "href"

    if (!href) {
      continue;
    } // Пропуск ссылок без href

    await crumb.click(); //Переход по ссылке

    await page.waitForLoadState(
      'networkidle'
    ); // Ожидание загрузки ссылки

    expect(page.url())
      .toContain(href); // Проверка url на содержание соответствующего href

    console.log(
      `Breadcrumb ${i} passed`
    ); // "Ссылка прошла проверку!"

    await page.goto(TARGET_URL); // Возвращение на исходную страницу
  }
});
