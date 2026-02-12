using ExcelBulkUploadAPI.Data;
using ExcelBulkUploadAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System.Data;
using System.Globalization;

namespace ExcelBulkUploadAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeeController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EmployeeController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Please upload a valid Excel file.");

            ExcelPackage.License.SetNonCommercialPersonal("Mohit Kumar");

            var employees = new List<Employee>();

            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);

                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets[0];
                    int rowCount = worksheet.Dimension.Rows;
                    int colCount = worksheet.Dimension.Columns;

                    var headerMap = new Dictionary<string, int>();

                    // Header Mapping
                    for (int col = 1; col <= colCount; col++)
                    {
                        var header = worksheet.Cells[1, col].Text.Trim();
                        if (!string.IsNullOrEmpty(header))
                        {
                            headerMap[header] = col;
                        }
                    }

                    // Read Rows
                    for (int row = 2; row <= rowCount; row++)
                    {
                        var employeeCode = worksheet.Cells[row, headerMap["EmployeeCode"]].Text.Trim();

                        if (string.IsNullOrWhiteSpace(employeeCode))
                            continue;

                        var employee = new Employee
                        {
                            EmployeeCode = employeeCode,
                            FirstName = worksheet.Cells[row, headerMap["FirstName"]].Text.Trim(),
                            LastName = worksheet.Cells[row, headerMap["LastName"]].Text.Trim(),
                            Email = worksheet.Cells[row, headerMap["Email"]].Text.Trim(),
                            PhoneNumber = worksheet.Cells[row, headerMap["PhoneNumber"]].Text.Trim(),
                            Department = worksheet.Cells[row, headerMap["Department"]].Text.Trim(),
                            Designation = worksheet.Cells[row, headerMap["Designation"]].Text.Trim(),
                            Salary = decimal.TryParse(
                                worksheet.Cells[row, headerMap["Salary"]].Text.Trim(),
                                out decimal salaryValue) ? salaryValue : 0,
                            JoiningDate = DateTime.TryParse(
                                worksheet.Cells[row, headerMap["JoiningDate"]].Text.Trim(),
                                out DateTime joiningDateValue) ? joiningDateValue : DateTime.Now,
                            Status = worksheet.Cells[row, headerMap["Status"]].Text.Trim()
                        };

                        employees.Add(employee);
                    }
                }
            }

            int insertedCount = 0;

            foreach (var emp in employees)
            {
                var parameters = new[]
                {
                    new SqlParameter("@EmployeeCode", emp.EmployeeCode ?? (object)DBNull.Value),
                    new SqlParameter("@FirstName", emp.FirstName ?? (object)DBNull.Value),
                    new SqlParameter("@LastName", emp.LastName ?? (object)DBNull.Value),
                    new SqlParameter("@Email", emp.Email ?? (object)DBNull.Value),
                    new SqlParameter("@PhoneNumber", emp.PhoneNumber ?? (object)DBNull.Value),
                    new SqlParameter("@Department", emp.Department ?? (object)DBNull.Value),
                    new SqlParameter("@Designation", emp.Designation ?? (object)DBNull.Value),
                    new SqlParameter("@Salary", emp.Salary),
                    new SqlParameter("@JoiningDate", emp.JoiningDate),
                    new SqlParameter("@Status", emp.Status ?? (object)DBNull.Value)
                };

                var result = await _context.Database.ExecuteSqlRawAsync(
                    "EXEC InsertEmployeeWithDuplicateCheck @EmployeeCode, @FirstName, @LastName, @Email, @PhoneNumber, @Department, @Designation, @Salary, @JoiningDate, @Status",
                    parameters);

                if (result > 0)
                    insertedCount++;
            }

            return Ok($"{insertedCount} new records inserted successfully using Stored Procedure.");
        }
    }
}
