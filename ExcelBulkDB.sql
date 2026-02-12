USE ExcelBulkUploadDB;
GO

CREATE PROCEDURE InsertEmployeeWithDuplicateCheck
    @EmployeeCode NVARCHAR(50),
    @FirstName NVARCHAR(50),
    @LastName NVARCHAR(50),
    @Email NVARCHAR(100),
    @PhoneNumber NVARCHAR(20),
    @Department NVARCHAR(50),
    @Designation NVARCHAR(50),
    @Salary DECIMAL(18,2),
    @JoiningDate DATETIME,
    @Status NVARCHAR(20)
AS
BEGIN
    

    IF NOT EXISTS (
        SELECT 1 FROM Employees WHERE EmployeeCode = @EmployeeCode
    )
    BEGIN
        INSERT INTO Employees
        (EmployeeCode, FirstName, LastName, Email, PhoneNumber, Department, Designation, Salary, JoiningDate, Status)
        VALUES
        (@EmployeeCode, @FirstName, @LastName, @Email, @PhoneNumber, @Department, @Designation, @Salary, @JoiningDate, @Status)

        RETURN 1;
    END

    RETURN 0;
END
GO

TRUNCATE TABLE Employees;
DROP PROCEDURE InsertEmployeeWithDuplicateCheck

SELECT * FROM Employees

