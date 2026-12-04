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

    [Fact]
    public void An_employee_can_be_deactivated()
    {
        var employee = new Employee(1, "a@b.ch", "Anna Muster", EmployeeRole.CompanyAdmin);

        employee.Deactivate();

        employee.IsActive.ShouldBeFalse();
    }
}
