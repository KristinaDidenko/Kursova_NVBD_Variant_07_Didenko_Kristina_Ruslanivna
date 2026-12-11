/* Демонстрація для відео: база HR_OLTP (етапи 1-2) */
USE HR_OLTP;
SET NOCOUNT ON;

/* 1. Обсяги даних */
SELECT 'Employees' AS TableName, COUNT_BIG(*) AS Rows FROM dbo.Employees
UNION ALL SELECT 'PositionHistory', COUNT_BIG(*) FROM dbo.PositionHistory
UNION ALL SELECT 'Vacations',       COUNT_BIG(*) FROM dbo.Vacations
UNION ALL SELECT 'PayrollAccruals', COUNT_BIG(*) FROM dbo.PayrollAccruals;

/* 2. Тригер: відпустка, що перетинається з наявною, відхиляється (помилка 50001) */
SELECT VacationID, EmployeeID, StartDate, EndDate FROM dbo.Vacations WHERE VacationID = 110;

DECLARE @NewVac INT;
BEGIN TRY
    EXEC dbo.usp_RegisterVacation @EmployeeID = 5, @VacationTypeID = 1,
         @StartDate = '2025-04-03', @EndDate = '2025-04-08', @NewVacationID = @NewVac OUTPUT;
    SELECT N'ПРОВАЛ: відпустку додано' AS Result;
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER() AS ErrNo, ERROR_MESSAGE() AS Msg;
END CATCH;
/* 3. Збережена процедура звіту: працівники відділу 1 */
EXEC dbo.usp_Report_DepartmentEmployees @DepartmentID = 1;