using Bank_Managemenrt_System;

using Xunit;



namespace Bank_Managemenrt_System.Tests.Unit

{

    public class PermissionTests

    {

        [Fact]

        public void AdminAll_GrantsEveryPermission()

        {

            var p = UserPermissionSet.AdminAll();

            Assert.True(p.Finance && p.Loans && p.Deposits && p.Withdrawals && p.Transfers && p.Reports && p.UserManagement);

        }



        [Fact]

        public void EmployeeDefaults_GrantsOperationalPermissions()

        {

            var p = UserPermissionSet.EmployeeDefaults();

            Assert.True(p.Deposits && p.Withdrawals && p.Transfers && p.Reports);

            Assert.False(p.Finance);

            Assert.False(p.UserManagement);

        }



        [Fact]

        public void ClientDefaults_GrantsLimitedPermissions()

        {

            var p = UserPermissionSet.ClientDefaults();

            Assert.True(p.Deposits && p.Withdrawals && p.Transfers);

            Assert.False(p.Finance);

            Assert.False(p.UserManagement);

        }



        [Fact]

        public void ToSummary_ListsEnabledPermissions()

        {

            var summary = UserPermissionSet.EmployeeDefaults().ToSummary();

            Assert.Contains("Deposits", summary);

            Assert.DoesNotContain("Finance", summary);

            Assert.DoesNotContain("User Mgmt", summary);

        }



        [Fact]

        public void CanAccessAdminView_RespectsUserManagement()

        {

            Session.Permissions = new UserPermissionSet { UserManagement = true };

            Assert.True(PermissionHelper.CanAccessAdminView("All Users"));



            Session.Permissions = new UserPermissionSet();

            Assert.False(PermissionHelper.CanAccessAdminView("All Users"));

        }



        [Fact]

        public void CanAccessAdminView_FinanceRequiresAdminRole()

        {

            Session.Role = "Admin";

            Session.Permissions = UserPermissionSet.AdminAll();

            Assert.True(PermissionHelper.CanAccessAdminView("Finance"));



            Session.Role = "Employee";

            Session.Permissions = UserPermissionSet.EmployeeDefaults();

            Assert.False(PermissionHelper.CanAccessAdminView("Finance"));

        }



        [Fact]

        public void CanAccessAdminView_SystemAlwaysAllowed()

        {

            Session.Permissions = new UserPermissionSet();

            Assert.True(PermissionHelper.CanAccessAdminView("System"));

            Assert.True(PermissionHelper.CanAccessAdminView("Settings"));

        }

    }

}


