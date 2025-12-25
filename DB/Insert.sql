USE ChineseSchool;
GO

-- Очищаем таблицы если нужно
DELETE FROM Payments;
DELETE FROM Schedule;
DELETE FROM StudentCourses;
DELETE FROM Lessons;
DELETE FROM Courses;
DELETE FROM Students;

-- Заполняем учеников
INSERT INTO Students (FullName, Phone, Level) VALUES 
('Иван Петров', '+7 999 123-45-67', 'Beginner'),
('Мария Сидорова', '+7 999 234-56-78', 'Intermediate'),
('Алексей Козлов', '+7 999 345-67-89', 'Beginner'),
('Елена Новикова', '+7 999 456-78-90', 'Advanced'),
('Дмитрий Волков', '+7 999 567-89-01', 'Intermediate');

-- Заполняем курсы
INSERT INTO Courses (Name, Price) VALUES 
('Китайский для начинающих', 5000),
('Разговорный китайский', 7000),
('Деловой китайский', 9000),
('Подготовка к HSK 1', 6000);

-- Заполняем уроки для курса "Китайский для начинающих"
INSERT INTO Lessons (CourseId, Title, Duration) VALUES 
(1, 'Приветствие и основы пиньиня', 45),
(1, 'Цифры и счет', 50),
(1, 'Семья и личные местоимения', 55),
(1, 'Еда и напитки', 60);

-- Заполняем уроки для курса "Разговорный китайский"
INSERT INTO Lessons (CourseId, Title, Duration) VALUES 
(2, 'Повседневные диалоги', 60),
(2, 'Идиомы и пословицы', 65),
(2, 'Обсуждение погоды', 55),
(2, 'Путешествия и транспорт', 70);

-- Записываем учеников на курсы (уникальные комбинации)
INSERT INTO StudentCourses (StudentId, CourseId, Progress) VALUES 
(1, 1, 25),  -- Иван на курсе для начинающих
(2, 2, 50),  -- Мария на разговорном
(3, 1, 75),  -- Алексей на курсе для начинающих
(4, 3, 10),  -- Елена на деловом китайском
(5, 2, 100), -- Дмитрий на разговорном
(1, 4, 0);   -- Иван на подготовке к HSK

-- Заполняем расписание (используем корректные даты)
INSERT INTO Schedule (StudentId, LessonDate, Topic) VALUES 
(1, DATEADD(DAY, 1, GETDATE()), 'Повторение пиньиня'),
(2, DATEADD(HOUR, 4, DATEADD(DAY, 1, GETDATE())), 'Разговорная практика'),
(3, DATEADD(DAY, 2, GETDATE()), 'Иероглифы первой недели'),
(4, DATEADD(HOUR, 5, DATEADD(DAY, 2, GETDATE())), 'Деловая переписка'),
(5, DATEADD(DAY, 3, GETDATE()), 'Подготовка к экзамену');

-- Заполняем платежи (используем корректные даты)
INSERT INTO Payments (StudentId, Amount, PaymentDate) VALUES 
(1, 5000, DATEADD(DAY, -10, GETDATE())),
(2, 7000, DATEADD(DAY, -8, GETDATE())),
(3, 5000, DATEADD(DAY, -5, GETDATE())),
(4, 9000, DATEADD(DAY, -3, GETDATE())),
(5, 7000, GETDATE()),
(1, 6000, DATEADD(DAY, -1, GETDATE()));