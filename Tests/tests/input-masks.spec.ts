import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Input masks validation', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const maskedInputs = page.locator(`
    input[type="tel"],
    input[inputmode="numeric"],
    input[name*="phone"],
    input[name*="date"]
  `); // Все поля ввода на странице, потенциально использующие маски ввода или авто-форматирование

  const count =
    await maskedInputs.count(); // Подсчёт полей ввода

  console.log(`Masked inputs found: ${count}`); // Вывод количества найденных полей ввода

  for (let i = 0; i < count; i++) { // Цикл обрабатывающий найденные поля ввода

    const input = maskedInputs.nth(i); // Получение индекса полей ввода

    if (!(await input.isVisible())) { // Если поле не видимо
      continue; // Перейти к следующему в цикле
    } // Проверка видимости поля

    // Неверный формат

    await input.fill('abcdef'); // Ввод неверного формата

    const value =
      await input.inputValue(); // Получение фактического содержимого поля ввода

    console.log(`Mask result: ${value}`); // Вывод ответа на неверный формат

    // Проверка цифр

    await input.fill('1234567890'); // Ввод цифер

    const numericValue =
      await input.inputValue(); // Получение фактического содержимого поля ввода

    expect(numericValue.length)
      .toBeGreaterThan(0); // Проверка, что поле не очистилось после ввода цифр

    console.log(`Masked input ${i} tested`); // "Поле успешно прошло проверку!"
  }
});
