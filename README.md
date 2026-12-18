<img width="686" height="493" alt="image" src="https://github.com/user-attachments/assets/2f63ecb6-b955-4284-b4e4-db246a132f6e" />

# stlink-gui

[![License](https://img.shields.io/badge/License-BSD_3--Clause-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white)]()
[![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.7.2-512BD4?logo=.net&logoColor=white)]()

Графический интерфейс (GUI) для Windows, представляющий собой переработку оригинальной утилиты `stlink-gui` из проекта **stlink-org**. Приложение предназначено для удобной работы с программаторами ST-LINK и прошивки микроконтроллеров семейства **STM32** без необходимости использовать командную строку.

## Основные возможности

* **Подключение к микроконтроллеру:** определение подключённого программатора ST-LINK и чтение информации о целевом чипе STM32.
* **Прошивка памяти (Flash):** удобный диалог выбора файла прошивки (`.bin`, `.hex`) и записи во флеш-память микроконтроллера.
* **Очистка памяти (Erase):** полное или частичное стирание памяти устройства через отдельное окно управления.
* **Чтение памяти (Export)** сохранение дампа памяти микроконтроллера в файл.
* **Просмотр памяти:** инспекция содержимого памяти микроконтроллера в графическом окне.

## Требования

* **ОС:** Windows 10 / 11 (x64 / x86)
* **Платформа:** .NET Framework 4.7.2
* **Среда разработки (для сборки):** Visual Studio 2022 или новее с компонентом разработки приложений .NET Framework
* **Зависимости и драйверы:**
  * Драйверы ST-LINK USB
  * Нативные библиотеки из адаптированного проекта [EgorKin/stlink](https://github.com/EgorKin/stlink):
    * `stlink_wrapper.dll`
    * `stlink.dll`
    * `libusb-1.0.dll`

## Сборка из исходного кода

1. Клонируйте репозиторий:
   ```bash
   git clone https://github.com
   cd stlink-gui
   ```
2. Откройте файл решения `stlink-gui.sln` в **Visual Studio**.
3. Выберите конфигурацию сборки (`Release` или `Debug`) и целевую платформу (`x64` или `x86`, соответствующую разрядности ваших DLL-библиотек).
4. Соберите решение (`Ctrl + Shift + B`).
5. Соберите и скопируйте актуальные библиотеки `stlink.dll`, `stlink_wrapper.dll` и `libusb-1.0.dll` из [EgorKin/stlink](https://github.com/EgorKin/stlink) в директорию с собранным исполняемым файлом `StlinkGui.exe`.
6. Скопируйте описания процессоров (всю папку chips) из проекта [EgorKin/stlink](https://github.com/EgorKin/stlink) (либо из проекта **stlink-org**) из папки /config в директорию с собранным исполняемым файлом `StlinkGui.exe`.

## Использование

1. Подключите программатор ST-LINK (V2, V2-1 или V3) и целевую плату STM32 к ПК.
2. Запустите `StlinkGui.exe` (убедитесь, что `stlink.dll`, `stlink_wrapper.dll` и `libusb-1.0.dll` находятся рядом с исполняемым файлом).
3. Нажмите кнопку подключения (**Connect**), чтобы считать параметры микроконтроллера.
4. Используйте кнопки **Open** для выбора файла и **Flash** для записи прошивки или **Erase** для очистки памяти.

## Структура проекта

* `MainWindow.xaml` / `MainWindow.xaml.cs` — главное окно приложения и логика отображения данных.
* `FlashDialog.xaml` / `FlashDialog.xaml.cs` — диалоговое окно записи прошивки.
* `EraseDialog.xaml` / `EraseDialog.xaml.cs` — диалоговое окно очистки памяти.
* `StlinkNative.cs` — обёртка для вызова нативных функций из C#.

## Лицензия

Проект распространяется под лицензией **BSD 3-Clause License**. Подробности смотрите в файле [LICENSE](LICENSE).
