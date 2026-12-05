using TimeClock.Domain.Employees;

namespace TimeClock.UnitTests.Domain;

public sealed class EmployeeTests
{
    [Fact]
    public void A_new_employee_is_active_with_a_lower_case_email()
    {
        var employee = new Employee(1, " Anna.Muster@Acme.CH ", "Anna Muster", EmployeeRole.Employee);

        employee.Email.ShouldBe("anna.muster@acme.ch");
        employee.IsActive.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, "a@b.ch")]
    [InlineData(1, "not-an-email")]
    [InlineData(1, "")]
    public void Invalid_input_is_refused(int companyId, string email)
    {
        Should.Throw<ArgumentException>(() => new Employee(companyId, email, "Anna Muster", EmployeeRole.Employee));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("123456789", false)] // 9 characters
    [InlineData("1234567890", true)] // the minimum, 10 (D-063)
    [InlineData("correct horse battery staple", true)]
    public void A_password_needs_at_least_ten_characters(string? password, bool acceptable)
    {
        Employee.IsAcceptablePassword(password).ShouldBe(acceptable);
    }

    [Fact]
    public void A_new_employee_has_no_password_until_a_hash_is_set()
    {
        var employee = new Employee(1, "a@b.ch", "Anna Muster", EmployeeRole.Employee);
        employee.PasswordHash.ShouldBeNull();

        employee.SetPasswordHash("AQAAAAIAAYagAAAAE...");

        employee.PasswordHash.ShouldBe("AQAAAAIAAYagAAAAE...");
        Should.Throw<ArgumentException>(() => employee.SetPasswordHash(" "));
    }

    [Fact]
    public void An_employee_can_be_deactivated()
    {
        var employee = new Employee(1, "a@b.ch", "Anna Muster", EmployeeRole.CompanyAdmin);

        employee.Deactivate();

        employee.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void A_deactivated_employee_can_be_reactivated()
    {
        var employee = new Employee(1, "a@b.ch", "Anna Muster", EmployeeRole.Employee);
        employee.Deactivate();

        employee.Reactivate();

        employee.IsActive.ShouldBeTrue();
        employee.Role.ShouldBe(EmployeeRole.Employee);
    }
}
