import { test, expect } from '@playwright/test';
import { TARGET_URL } from '../utils/env';

test('No console errors', async ({ page }) => {

  const errors: string[] = []; // Массив текстов ошибок из консоли

  page.on('console', msg => {
 
    if (msg.type() === 'error') { // Если тип сообщения ошибка
      errors.push(msg.text()); // Сохранить в массив
    }
  });

  await page.goto(TARGET_URL); // Загрузка страницы

  if (errors.length > 0) { // Если в консоли найдены сообщения об ошибках
    console.log('\nНайдены ошибки в консоли:');

    for (const error of errors) {
      console.log(`- ${error}`);
    } // Вывод всех ошибок в терминал
  }

  expect(errors.length).toBe(0); // Проверка на наличие ошибок

});
