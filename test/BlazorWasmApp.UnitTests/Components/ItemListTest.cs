using System.Net;
using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Components;
using Devpro.SalesPortal.BlazorWasmApp.Pages;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Components
{
    [Trait("Category", "UnitTests")]
    public class ItemListTest : ComponentTestBase
    {
        private static readonly CustomerDto s_acme = new() { Id = "1", Name = "Acme" };

        private static readonly CustomerDto s_globex = new() { Id = "2", Name = "Globex" };

        [Fact]
        public void List_ShowsTheItemsAsTiles_SortedByName()
        {
            Api.Answer("GET /customers", new[] { s_globex, s_acme });

            var list = RenderCustomers();

            list.WaitForAssertion(() => list.FindAll(".tile").Select(x => x.GetAttribute("aria-label")).Should().Equal("Acme", "Globex"));
            list.Find(".sub").TextContent.Should().Be("2 customers");
        }

        [Fact]
        public void List_WithOneItemInATable_SaysItInTheSingular()
        {
            Api.Answer("GET /opportunities", new[] { new OpportunityDto { Id = "1", Name = "Deal" } });

            var list = Render<ItemList<OpportunityDto>>(p => p
                .Add(x => x.Title, "Opportunities").Add(x => x.Singular, "opportunity").Add(x => x.Resource, "opportunities").Add(x => x.Eyebrow, "Pipeline"));

            list.WaitForAssertion(() => list.Find(".sub").TextContent.Should().Be("1 opportunity"));
            list.Find("table .row-btn").TextContent.Should().Contain("Deal");
            list.Find(".panel").TextContent.Should().Contain("Pick an opportunity");
        }

        [Fact]
        public void List_WithoutItem_InvitesToCreateOne()
        {
            Api.Answer("GET /customers", Array.Empty<CustomerDto>());

            var list = RenderCustomers();

            list.WaitForAssertion(() => list.Find("section .empty strong").TextContent.Should().Be("No customers yet"));
            list.Find(".panel").TextContent.Should().Contain("Pick a customer");
        }

        [Fact]
        public void Search_WithoutMatch_SaysSo()
        {
            Api.Answer("GET /customers", new[] { s_acme });
            var list = RenderCustomers();
            list.WaitForAssertion(() => list.FindAll(".tile").Should().ContainSingle());

            list.Find("#search").Input(" Initech ");

            list.Find("section .empty").TextContent.Should().Contain("Nothing is named like \"Initech\"");
        }

        [Fact]
        public void List_WithAnUnreachableService_OffersToRetry()
        {
            Api.IsUnreachable = true;
            var list = RenderCustomers();
            list.WaitForAssertion(() => list.Find("[role=alert]").TextContent.Should().Contain("could not be loaded"));

            Api.IsUnreachable = false;
            Api.Answer("GET /customers", new[] { s_acme });
            list.Find("[role=alert] button").Click();

            list.WaitForAssertion(() => list.FindAll(".tile").Should().ContainSingle());
            list.FindAll("[role=alert]").Should().BeEmpty();
        }

        [Fact]
        public void Select_OpensTheItem_AndSaveUpdatesIt()
        {
            Api.Answer("GET /customers", new[] { s_acme });
            Api.Answer("GET /customers/1", s_acme);
            Api.Answer("PUT /customers/1", HttpStatusCode.NoContent);
            var list = RenderCustomers();
            list.WaitForAssertion(() => list.Find(".tile").Click());
            list.WaitForAssertion(() => list.Find(".panel h2").TextContent.Should().Be("Acme"));

            list.Find("#item-name").Change("Acme Corp");
            list.Find(".panel h2").TextContent.Should().Be("Acme", "the title keeps the stored name until it is saved");
            list.Find("form").Submit();

            list.WaitForAssertion(() => Toasts.Text.Should().Be("Customer saved"));
            Api.Calls.Should().Contain(x => x.Call == "PUT /customers/1" && x.Body!.Contains("Acme Corp"));
            list.Find(".panel").TextContent.Should().Contain("Pick a customer");
        }

        [Fact]
        public void Create_PostsTheNewItem()
        {
            Api.Answer("GET /customers", Array.Empty<CustomerDto>());
            Api.Answer("POST /customers", HttpStatusCode.Created);
            var list = RenderCustomers();
            list.WaitForAssertion(() => list.Find(".head .btn-primary").Click());
            list.Find(".panel h2").TextContent.Should().Be("New customer");
            list.FindAll(".btn-danger").Should().BeEmpty();

            list.Find("#item-name").Change("Initech");
            list.Find("form").Submit();

            list.WaitForAssertion(() => Api.Calls.Should().Contain(x => x.Call == "POST /customers" && x.Body!.Contains("Initech")));
        }

        [Fact]
        public void Save_WithARefusal_KeepsThePanelOpenWithTheError()
        {
            Api.Answer("GET /customers", Array.Empty<CustomerDto>());
            Api.Answer("POST /customers", HttpStatusCode.BadRequest);
            var list = RenderCustomers(startWithCreate: true);
            list.WaitForAssertion(() => list.Find("#item-name").Change("Initech"));

            list.Find("form").Submit();

            list.WaitForAssertion(() => list.Find(".panel [role=alert]").TextContent.Should().Contain("was not saved: the service answered 400"));
            list.Find("#item-name").GetAttribute("value").Should().Be("Initech");
        }

        [Fact]
        public void Save_WithAnUnreachableService_ShowsTheError()
        {
            Api.Answer("GET /customers", Array.Empty<CustomerDto>());
            var list = RenderCustomers(startWithCreate: true);
            list.WaitForAssertion(() => list.Find("#item-name").Change("Initech"));
            Api.IsUnreachable = true;

            list.Find("form").Submit();

            list.WaitForAssertion(() => list.Find(".panel [role=alert]").TextContent.Should().Contain("not reachable"));
        }

        [Fact]
        public void Delete_RemovesTheItem_AndUndoCreatesItAgain()
        {
            Api.Answer("GET /customers", new[] { s_acme });
            Api.Answer("GET /customers/1", s_acme);
            Api.Answer("DELETE /customers/1", HttpStatusCode.NoContent);
            Api.Answer("POST /customers", HttpStatusCode.Created);
            var list = RenderCustomers(openId: "1");
            list.WaitForAssertion(() => list.Find(".btn-danger").Click());
            list.WaitForAssertion(() => Toasts.Text.Should().Be("\"Acme\" deleted"));

            list.InvokeAsync(Toasts.Undo!);

            list.WaitForAssertion(() => Api.Calls.Should().Contain(x => x.Call == "POST /customers" && x.Body!.Contains("Acme")));
        }

        [Fact]
        public void Open_WithAnUnknownItem_ShowsTheError()
        {
            Api.Answer("GET /customers", new[] { s_acme });
            Api.Answer("GET /customers/9", _ => throw new HttpRequestException("gone"));

            var list = RenderCustomers(openId: "9");

            list.WaitForAssertion(() => list.Find("[role=alert]").TextContent.Should().Contain("The customer could not be loaded."));
        }

        [Fact]
        public async Task Shortcuts_CreateAndClose()
        {
            Api.Answer("GET /customers", new[] { s_acme });
            var list = RenderCustomers();
            list.WaitForAssertion(() => list.FindAll(".tile").Should().ContainSingle());

            await list.InvokeAsync(() => Shortcuts.OnShortcut("n"));
            list.Find(".panel h2").TextContent.Should().Be("New customer");

            await list.InvokeAsync(() => Shortcuts.OnShortcut("escape"));
            list.Find(".panel").TextContent.Should().Contain("Pick a customer");

            list.Find(".head .btn-primary").Click();
            list.Find(".panel .btn-ghost").Click();
            list.Find(".panel").TextContent.Should().Contain("Pick a customer");
        }

        [Fact]
        public void Pages_PassTheQueryToTheList()
        {
            Api.Answer("GET /customers", Array.Empty<CustomerDto>());
            Api.Answer("GET /opportunities", new[] { new OpportunityDto { Id = "5", Name = "Deal" } });
            Api.Answer("GET /opportunities/5", new OpportunityDto { Id = "5", Name = "Deal" });
            var navigation = Services.GetRequiredService<NavigationManager>();

            navigation.NavigateTo("customers?create=true");
            var customers = Render<CustomerList>();
            customers.WaitForAssertion(() => customers.Find(".panel h2").TextContent.Should().Be("New customer"));

            navigation.NavigateTo("opportunities?open=5");
            var opportunities = Render<OpportunityList>();
            opportunities.WaitForAssertion(() => opportunities.Find(".panel h2").TextContent.Should().Be("Deal"));
        }

        private IRenderedComponent<ItemList<CustomerDto>> RenderCustomers(bool startWithCreate = false, string? openId = null) =>
            Render<ItemList<CustomerDto>>(p => p
                .Add(x => x.Title, "Customers")
                .Add(x => x.Singular, "customer")
                .Add(x => x.Resource, "customers")
                .Add(x => x.Eyebrow, "Accounts")
                .Add(x => x.Tiles, true)
                .Add(x => x.StartWithCreate, startWithCreate)
                .Add(x => x.OpenId, openId));
    }
}
