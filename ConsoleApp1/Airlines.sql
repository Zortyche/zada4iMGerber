-- 1. Имена всех пассажиров
SELECT name FROM Passenger;

-- 2. Названия всех авиакомпаний
SELECT name FROM Company;

-- 3. Рейсы из Москвы
SELECT * FROM Trip WHERE town_from = 'Moscow';

-- 4. Имена, оканчивающиеся на man
SELECT name FROM Passenger WHERE name LIKE '%man';

-- 5. Количество рейсов на TU-134
SELECT COUNT(*) AS flight_count FROM Trip WHERE plane = 'TU-134';

-- 6. Компании, выполнявшие рейсы на Boeing
SELECT DISTINCT c.name
FROM Company c
JOIN Trip t ON t.company = c.id
WHERE t.plane = 'Boeing';

-- 7. Модели самолётов, на которых можно прилететь в Москву
SELECT DISTINCT plane FROM Trip WHERE town_to = 'Moscow';
