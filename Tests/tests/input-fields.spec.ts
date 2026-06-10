import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('Input fields validation', async ({ page }) => {

  await page.goto(TARGET_URL); // Ожидание загрузки страницы

  const inputs = page.locator(`
    input[type="text"],
    input[type="email"],
    input:not([type])
  `); // Все текстовые поля ввода

  const count = await inputs.count(); // Счётчик полей ввода

  console.log(`Inputs found: ${count}`); // Вывод количества полей

  for (let i = 0; i < count; i++) { // Цикл обрабатывающий поля ввода

    const input = inputs.nth(i); // Получение индексов полей

    // Проверка видимости

    if (!(await input.isVisible())) { // Если поле не видимое
      continue; // Перейти к следующему полю
    } // Проверка видимости поля

    // Пустое значение

    await input.fill(''); // Ввод пустого поля

    const emptyValue = await input.inputValue(); // Содержимое поля после (пустого) ввода

    expect(emptyValue).toBe(''); // Поле должно быть пустым

    // Длинный текст

    const longText = 'A'.repeat(500); // Вводимый текст

    await input.fill(longText); // Ввод текста в поле

    const currentValue = await input.inputValue(); // Содержимое поля после ввода

    expect(currentValue.length).toBeGreaterThan(0); // Поле не должно быть пустым

    // SQL Injection

    const sqlInjection = `' OR 1=1 --`; // SQL инъекция

    await input.fill(sqlInjection); // Ввод SQL инъекции в поле

    await expect(input).toHaveValue(sqlInjection); // Проверка, что введённое значение сохранилось

    // XSS

    const xssPayload =
      `<script>alert('xss')</script>`; // Вводимый XSS

    await input.fill(xssPayload); // Ввод XSS в поле

    await expect(input).toHaveValue(xssPayload); // Проверка, что строка сохранилась

    console.log(`Input ${i} tested`); // "Поле прошло проверку!"
  }
});
