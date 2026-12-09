using Application.Commands.ModdedTemplateCommands;          // SetItemCommand
using Application.ErrorMessages;                            // NotFoundError, BusinessRuleError, UnexpectedError
using Application.Helpers;                                  // SetItemResult
using Application.OutBoundPort.IAssetRepository;            // IGetAssetByIdAsync
using Application.OutBoundPort.IModdedTemplateRepository;   // IGetModdedTemplateByIdAsync, IUpdateModdedTemplateAsync
using Application.OutBoundPort.ITemplateRepository;         // IGetTemplateByTypeAsync
using Application.UseCases.ModdedTemplates;                 // SetItemUseCase
using Domain.Entities;                                      // ModdedTemplate, Template, Asset
using Domain.Enums;                                         // AssetKind
using FluentResults;                                        // Result
using Moq;
using MoqTests.TestHelpers;                                 // MockTime

namespace MoqTests.UseCases.ModdedTemplates
{
    // Slots in TemplateTestData.Menu(): "title" (text, max 50), "image" (image), "button1" (button).
    public class SetItemMoqTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly Mock<IGetModdedTemplateByIdAsync> getModdedTemplate = new();
        private readonly Mock<IGetTemplateByTypeAsync> getTemplate = new();
        private readonly Mock<IGetAssetByIdAsync> getAsset = new();
        private readonly Mock<IUpdateModdedTemplateAsync> update = new();

        private readonly Guid projectId = Guid.NewGuid();
        private readonly Template template = TemplateTestData.Menu();
        private readonly ModdedTemplate moddedTemplate;

        public SetItemMoqTests()
        {
            moddedTemplate = ModdedTemplate.Create(projectId, template, "Forside", null, 1);
            getModdedTemplate.Setup(g => g.GetModdedTemplateByIdAsync(moddedTemplate.Id, It.IsAny<CancellationToken>())).ReturnsAsync(moddedTemplate);
            getTemplate.Setup(g => g.GetTemplateByTypeAsync(TemplateTestData.MenuType, It.IsAny<CancellationToken>())).ReturnsAsync(template);
        }

        private SetItemUseCase CreateUseCase() => new(getModdedTemplate.Object, getTemplate.Object, getAsset.Object, update.Object);

        private Task<Result<SetItemResult>> SetItem(string slot, string? text = null, Guid? assetId = null, Guid? target = null)
            => CreateUseCase().SetItemAsync(new SetItemCommand(moddedTemplate.Id, slot, text, assetId, target), Ct);

        // Another modded template "in the database".
        private ModdedTemplate ExistingModdedTemplate(Guid inProject)
        {
            var other = ModdedTemplate.Create(inProject, template, "Underside", null, 2);
            getModdedTemplate.Setup(g => g.GetModdedTemplateByIdAsync(other.Id, It.IsAny<CancellationToken>())).ReturnsAsync(other);
            return other;
        }

        private Asset ExistingAsset(AssetKind kind, string contentType)
        {
            var asset = Asset.Create(kind, "fil", "stored-fil", contentType, 1_000, MockTime.Now);
            getAsset.Setup(g => g.GetAssetByIdAsync(asset.Id, It.IsAny<CancellationToken>())).ReturnsAsync(asset);
            return asset;
        }

        private void AssertNothingSaved()
        {
            Assert.Empty(moddedTemplate.Items);
            update.Verify(u => u.UpdateModdedTemplateAsync(It.IsAny<ModdedTemplate>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        // ---------- Create vs replace (201 vs 200) ----------

        // Report Created when an empty slot is filled so callers know a new item was added.
        [Fact]
        public async Task Filling_an_empty_slot_is_Created()
        {
            var result = await SetItem("title", "Velkommen");

            Assert.True(result.IsSuccess);
            Assert.True(result.Value.Created);
            Assert.Equal("Velkommen", Assert.Single(moddedTemplate.Items).Text);
            update.Verify(u => u.UpdateModdedTemplateAsync(moddedTemplate, It.IsAny<CancellationToken>()), Times.Once);
        }

        // Replace an occupied slot and report an update so a slot does not gain a duplicate item.
        [Fact]
        public async Task Filling_a_filled_slot_replaces_it_and_is_not_Created()
        {
            await SetItem("title", "Velkommen");

            var result = await SetItem("title", "Goddag");

            Assert.True(result.IsSuccess);
            Assert.False(result.Value.Created);
            Assert.Equal("Goddag", Assert.Single(moddedTemplate.Items).Text);
        }

        // ---------- Slot rules ----------

        // Reject an unknown slot so content can only occupy positions defined by the layout.
        [Fact]
        public async Task Unknown_slot_is_BusinessRuleError()
        {
            var result = await SetItem("does-not-exist", "Tekst");

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        // Accept text exactly at the slot limit so users can use the full space allowed.
        [Fact]
        public async Task Text_at_the_slots_max_length_is_allowed()
        {
            var result = await SetItem("title", new string('a', 50));

            Assert.True(result.IsSuccess);
        }

        // Reject text over the slot limit so content follows the layout's rules.
        [Fact]
        public async Task Text_over_the_slots_max_length_is_BusinessRuleError()
        {
            var result = await SetItem("title", new string('a', 51));

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        // ---------- Files ----------

        // Allow an image in an image slot so supported media can be displayed.
        [Fact]
        public async Task Image_in_an_image_slot_is_allowed()
        {
            var image = ExistingAsset(AssetKind.Image, "image/png");

            var result = await SetItem("image", assetId: image.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(image.Id, result.Value.Item.AssetId);
        }

        // Reject audio in an image slot so the renderer receives the expected media kind.
        [Fact]
        public async Task Audio_in_an_image_slot_is_BusinessRuleError()
        {
            var audio = ExistingAsset(AssetKind.Audio, "audio/mpeg");

            var result = await SetItem("image", assetId: audio.Id);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        // Reject missing media so the slot cannot store a broken reference.
        [Fact]
        public async Task Unknown_asset_is_NotFound()
        {
            var result = await SetItem("image", assetId: Guid.NewGuid());

            Assert.True(result.HasError<NotFoundError>());
            AssertNothingSaved();
        }

        // ---------- Buttons ----------

        // Allow a button to link to another page in the project so visitors can navigate between
        // pages.
        [Fact]
        public async Task Button_to_a_modded_template_in_the_same_project_is_allowed()
        {
            var target = ExistingModdedTemplate(inProject: projectId);

            var result = await SetItem("button1", "Til quizzen", target: target.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(target.Id, result.Value.Item.TargetModdedTemplateId);
        }

        // Reject a link to another project so navigation stays within the exhibition.
        [Fact]
        public async Task Button_to_a_modded_template_in_another_project_is_BusinessRuleError()
        {
            var target = ExistingModdedTemplate(inProject: Guid.NewGuid());

            var result = await SetItem("button1", "Til quizzen", target: target.Id);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        // Reject a nonexistent target so a button does not lead to a missing page.
        [Fact]
        public async Task Button_to_a_modded_template_that_does_not_exist_is_BusinessRuleError()
        {
            var result = await SetItem("button1", "Til quizzen", target: Guid.NewGuid());

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        // Reject a link back to the same page so the button makes meaningful progress.
        [Fact]
        public async Task Button_to_its_own_modded_template_is_BusinessRuleError()
        {
            var result = await SetItem("button1", "Til mig selv", target: moddedTemplate.Id);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        // Allow targets only on buttons so non-interactive content cannot store navigation links.
        [Fact]
        public async Task Only_buttons_can_lead_somewhere()
        {
            var target = ExistingModdedTemplate(inProject: projectId);

            var result = await SetItem("title", "Tekst", target: target.Id);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertNothingSaved();
        }

        // ---------- Missing data ----------

        // Return NotFound for an unknown page so no slot content is changed.
        [Fact]
        public async Task Unknown_modded_template_is_NotFound()
        {
            var result = await CreateUseCase().SetItemAsync(new SetItemCommand(Guid.NewGuid(), "title", "Tekst", null, null), Ct);

            Assert.True(result.HasError<NotFoundError>());
            AssertNothingSaved();
        }

        // Report a missing catalog layout as an unexpected error because the saved page cannot be
        // edited safely.
        [Fact]
        public async Task Template_removed_from_the_catalog_is_UnexpectedError()
        {
            getTemplate.Setup(g => g.GetTemplateByTypeAsync(TemplateTestData.MenuType, It.IsAny<CancellationToken>())).ReturnsAsync((Template?)null);

            var result = await SetItem("title", "Tekst");

            Assert.True(result.HasError<UnexpectedError>());
            AssertNothingSaved();
        }
    }
}
