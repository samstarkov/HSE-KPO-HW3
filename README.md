# Домашнее задание 3 по курсу "Конструирование ПО"

## О проекте
Разработана микросервисная архитектура серверной части веб-приложения:
cоздано три микросервиса, согласно заданию. Выполнено на языке C# (версия .net - 9.0).

### Микросервисы:

#### API Gateway
Cервис-посредник, принимающий все запросы от клиентов и маршрутизирующим их к соответствующим микросервисам (http://localhost:8000/)
- POST /api/Gateway/upload` - Загрузить файл
- GET /api/Gateway/files` - Получить список файлов
- POST /api/Gateway/analyze/{fileId}` - Анализ файла
- GET /api/Gateway/analysis/{fileId}` - Получить анализ файла
- POST /api/Gateway/compare` - Сравнить файлы на антиплагиат
- GET /api/Gateway/health` - Health check

Health check: http://localhost:8000/health

#### File Storing Service
Сервис, отвечающий за хранение и выдачу файлов (http://localhost:8001/swagger)
- POST /api/Files/upload` - Загрузить файл
- GET /api/Files` - Получить список всех файлов
- GET /api/Files/{id}` - Получить файл
- DELETE /api/Files/{id}` - Удалить файл
- GET /api/Files/search` - Найти файл по параметру

Health check: http://localhost:8001/health

#### File Analysis Service
- Сервис, отвечающий только за проведение анализа, хранение результатов (отчетов) и выдачу отчетов (http://localhost:8002/swagger)
- POST /api/Analysis/analyze/{fileId}` - Анализ файла
- GET /api/Analysis/{fileId}` - Получить анализы файла по id
- GET /api/Analysis` - Получить анализы всех файлов
- POST /api/Analysis/compare` - Сравнение файлов на антиплагиат

Health check: http://localhost:8002/health

## Запуск

``` bash
git clone https://github.com/samstarkov/HSE-KPO-HW3.git
cd HSE-KPO-HW3
docker-compose up --build
```
