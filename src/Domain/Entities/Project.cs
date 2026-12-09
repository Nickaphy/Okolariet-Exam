using Domain.ValueObjects;
using Domain.Exceptions; 

namespace Domain.Entities
{
    // One exhibition: shared appearance and start page. All its pages (ModdedTemplates) belong to it.
    public class Project : AggregateRoot
    {
        // Limit comes from the API contract (openapi.yaml).
        public const int NameMaxLength = 120;

        public string Name { get; private set; } = "";

        public Appearance Appearance { get; private set; } = Appearance.Empty;

        // The page the kiosk shows first. Null until one is chosen.
        public Guid? MainModdedTemplateId { get; private set; }

        // Latest published version number; null if never published.
        public int? LatestVersionNumber { get; private set; }

        private Project() { }

        public static void Validate(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ValidationException("Project name cannot be empty.");

            if (name.Trim().Length > NameMaxLength)
                throw new ValidationException($"Project name cannot be longer than {NameMaxLength} characters.");
        }

        public static Project Create(string name, Appearance? appearance = null)
        {
            Validate(name);
            return new Project { Name = name.Trim(), Appearance = appearance ?? Appearance.Empty };
        }

        // Whether the start page belongs to this project is checked in UpdateProjectUseCase, since Project doesn't know its pages.
        public void Update(string name, Guid? mainModdedTemplateId, Appearance? appearance)
        {
            Validate(name);
            Name = name.Trim();
            MainModdedTemplateId = mainModdedTemplateId;
            Appearance = appearance ?? Appearance.Empty;
        }

        public void RegisterPublishedVersion(int versionNumber) => LatestVersionNumber = versionNumber;
    }
}