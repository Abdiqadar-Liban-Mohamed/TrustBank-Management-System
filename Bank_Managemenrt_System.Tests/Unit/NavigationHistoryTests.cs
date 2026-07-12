using Bank_Managemenrt_System;

using Xunit;



namespace Bank_Managemenrt_System.Tests.Unit

{

    public class NavigationHistoryTests

    {

        [Fact]

        public void Record_PushesPreviousView()

        {

            var nav = new NavigationHistory();

            nav.Record("Dashboard", "Accounts");

            Assert.Equal("Dashboard", nav.PeekBackTarget());

        }



        [Fact]

        public void GoBack_ReturnsPreviousView()

        {

            var nav = new NavigationHistory();

            nav.Record("Dashboard", "Finance");

            nav.Record("Finance", "Loans");



            Assert.Equal("Finance", nav.GoBack("Loans"));

            nav.EndNavigation();

            Assert.Equal("Dashboard", nav.PeekBackTarget());

            Assert.Equal("Loans", nav.PeekForwardTarget());

        }



        [Fact]

        public void GoForward_ReturnsNextViewAfterBack()

        {

            var nav = new NavigationHistory();

            nav.Record("Dashboard", "Accounts");

            nav.GoBack("Accounts");

            nav.EndNavigation();



            Assert.Equal("Accounts", nav.GoForward("Dashboard"));

            nav.EndNavigation();

            Assert.Equal("Dashboard", nav.PeekBackTarget());

        }



        [Fact]

        public void Record_IgnoresSameView()

        {

            var nav = new NavigationHistory();

            nav.Record("Dashboard", "Dashboard");

            Assert.False(nav.CanGoBack);

        }



        [Fact]

        public void Clear_RemovesHistory()

        {

            var nav = new NavigationHistory();

            nav.Record("Dashboard", "Profile");

            nav.Clear();

            Assert.False(nav.CanGoBack);

            Assert.False(nav.CanGoForward);

        }

    }

}

