CREATE DATABASE ChineseSchool;
GO

USE ChineseSchool;
GO

-- Ученики
CREATE TABLE Students (
    Id INT PRIMARY KEY IDENTITY(1,1),
    FullName NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(20),
    Level NVARCHAR(20) DEFAULT 'Beginner',
    RegistrationDate DATETIME DEFAULT GETDATE()
);

-- Курсы
CREATE TABLE Courses (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL,
    Price DECIMAL(10,2) DEFAULT 0
);

-- Уроки
CREATE TABLE Lessons (
    Id INT PRIMARY KEY IDENTITY(1,1),
    CourseId INT FOREIGN KEY REFERENCES Courses(Id),
    Title NVARCHAR(100) NOT NULL,
    Duration INT -- минуты
);

-- Записи учеников на курсы
CREATE TABLE StudentCourses (
    StudentId INT FOREIGN KEY REFERENCES Students(Id),
    CourseId INT FOREIGN KEY REFERENCES Courses(Id),
    Progress INT DEFAULT 0, -- процент прохождения
    PRIMARY KEY (StudentId, CourseId)
);

-- Расписание занятий
CREATE TABLE Schedule (
    Id INT PRIMARY KEY IDENTITY(1,1),
    StudentId INT FOREIGN KEY REFERENCES Students(Id),
    LessonDate DATETIME NOT NULL,
    Topic NVARCHAR(200)
);

-- Платежи
CREATE TABLE Payments (
    Id INT PRIMARY KEY IDENTITY(1,1),
    StudentId INT FOREIGN KEY REFERENCES Students(Id),
    Amount DECIMAL(10,2) NOT NULL,
    PaymentDate DATETIME DEFAULT GETDATE()
);