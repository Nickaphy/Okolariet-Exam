using Application.InBoundPort.IVersionUseCases;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Templates;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Database
{
    // Seeds the Otto Odder exhibition from the prototype, publishes it, and adds five guests
    // who have finished the "Hjælp Otto" quiz and saved a score.
    // The database only exists locally, so this is the content everyone starts from after "docker compose down -v".
    // It only runs when there are no projects, so it never touches content staff have made.
    public sealed class OttoOdderSeeder(OkolarietDbContext db, IPublishVersionUseCase publish, ILogger<OttoOdderSeeder> logger)
    {
        // Area colours from the prototype. Each area's pages override the button colour;
        // everything else is inherited from the project's appearance.
        private const string Green = "#2F855A";
        private const string Orange = "#DD6B20";
        private const string Blue = "#247BA0";
        private const string Purple = "#805AD5";

        // "Hjælp Otto" is the prototype's sorting game quiz.
        // The four answers are steps of the waste hierarchy.
        private static readonly string[] Solutions =
            ["Genbrug eller reparation", "Genanvendelse", "Anden nyttiggørelse", "Bortskaffelse"];

        private static readonly (string Thing, int Best)[] OttosThings =
        [
            ("en cykel med punkteret dæk", 0),
            ("en mobiltelefon, der stadig virker", 0),
            ("en tom aluminiumsdåse", 1),
            ("et syltetøjsglas", 1),
            ("en stol med et løst ben", 0),
            ("en papæske", 1),
        ];

        // The four offers at RessourceCenter Vejle, with Otto's tip for each (texts from the prototype).
        private static readonly (string Name, string Description, string Tip)[] RcvOffers =
        [
            ("Læringsbroen",
                "Her kan besøgende få indblik i affaldets vej og lære om ressourcer, sortering og genanvendelse.",
                "Se godt efter. Kan du følge affaldets vej?"),
            ("Laboratoriet",
                "Et undersøgende læringsrum, hvor man kan arbejde praktisk, eksperimentere og blive klogere på materialer og ressourcer.",
                "Her må du gerne være nysgerrig og undersøge!"),
            ("Escaperummet",
                "En samarbejdsaktivitet, hvor deltagerne løser opgaver og gåder om affald, ressourcer og bæredygtighed.",
                "Samarbejde er en superkraft, når gåder skal løses."),
            ("Genbrugsbutikken",
                "Et sted, hvor brugbare ting får mulighed for at blive brugt igen i stedet for at blive til affald.",
                "Måske kan en andens gamle ting blive din nye favorit."),
        ];

        // Nickname (two seeded words plus a number) and how many of the six questions the guest got right.
        private static readonly (string Nickname, int Correct)[] Guests =
        [
            ("ModigOdder42", 6),
            ("KlogDelfin7", 5),
            ("GladPingvin15", 5),
            ("HurtigSæl88", 4),
            ("SnuRæv3", 2),
        ];

        public async Task SeedAsync(CancellationToken ct = default)
        {
            if (await db.Projects.AnyAsync(ct))
                return;

            var project = Project.Create("Otto Odder – affaldets verden",
                new Appearance("#E8F6F4", Green, "#18332F", "Verdana"));
            db.Projects.Add(project);

            var pages = new PageBuilder(db, project.Id);

            var menu = pages.Add("menu-buttons", "Forside")
                .Text("title", "Hej! Jeg er Otto Odder")
                .Text("intro", "Vil du med på opdagelse i affaldets verden?");

            // Path 1 is the waste hierarchy on one page
            var hierarchy = pages.Add("fact-steps", "Affaldshierarkiet")
                .Text("title", "Affaldshierarkiet: de bedste løsninger er øverst")
                .Text("step1", "1. Forebyggelse")
                .Text("step1Text", "Undgå at skabe affald. Tag fx en drikkedunk med i stedet for at købe en ny flaske.")
                .Text("step2", "2. Forberedelse til genbrug")
                .Text("step2Text", "Gør en ting klar til at blive brugt igen. Reparer fx en cykel med punkteret dæk.")
                .Text("step3", "3. Genanvendelse")
                .Text("step3Text", "Materialet bliver til nyt råmateriale. En aluminiumsdåse bliver fx til nyt metal.")
                .Text("step4", "4. Energi og bortskaffelse")
                .Text("step4Text", "Kan affaldet ikke genanvendes, bruges det til energi. Bortskaffelse er sidste løsning.");

            // Path 2 is the "Hjælp Otto" quiz, with its start page before and its result page after.
            var quizStart = pages.Add("quiz-start", "Hjælp Otto: start", Orange)
                .Text("title", "Hjælp Otto")
                .Text("intro", "Otto har fundet seks ting. Hjælp ham med at finde den bedste løsning for hver af dem.")
                .Text("startButton", "Start spillet");
            var quiz = pages.Add("quiz-classic", "Hjælp Otto", Orange);
            var quizResult = pages.Add("quiz-result", "Hjælp Otto: resultat", Orange)
                .Text("title", "Godt hjulpet!");
            quizStart.Next(quiz);
            quiz.Next(quizResult);

            var questions = OttosThings.Select((thing, index) =>
            {
                var question = Question.Create(quiz.Id, $"Hvad er den bedste løsning for {thing.Thing}?", null, index);
                for (var a = 0; a < Solutions.Length; a++)
                    question.AddAnswer(Solutions[a], a == thing.Best, null, a);
                return question;
            }).ToList();
            db.Questions.AddRange(questions);

            // Path 3 explains what happens to an aluminium can.
            var aluminium = pages.Add("fact-steps", "Aluminiums rejse", Blue)
                .Text("title", "Hvad sker der med en aluminiumsdåse?")
                .Text("step1", "Indsamling")
                .Text("step1Text", "Dåserne bliver indsamlet og kørt til sortering.")
                .Text("step2", "Sortering")
                .Text("step2Text", "Aluminium bliver sorteret fra de andre materialer.")
                .Text("step3", "Rensning og neddeling")
                .Text("step3Text", "Dåserne bliver renset og delt i mindre stykker.")
                .Text("step4", "Smeltning og nyt produkt")
                .Text("step4Text", "Aluminium smeltes og bliver til råmateriale for nye produkter.");

            // Path 4is a sub-menu with one fact page per offer at RessourceCenter Vejle.
            var rcv = pages.Add("menu-buttons", "Mød Otto på RCV", Purple)
                .Text("title", "Mød Otto på RCV")
                .Text("intro", "På RessourceCenter Vejle kan du opleve, undersøge og lære mere om affald, ressourcer, genbrug og genanvendelse.");

            for (var i = 0; i < RcvOffers.Length; i++)
            {
                var (name, description, tip) = RcvOffers[i];
                var offer = pages.Add("fact-image-text", name, Purple)
                    .Text("title", name)
                    .Text("body", $"{description} Otto anbefaler: {tip}");
                rcv.Button(i + 1, name, offer);
            }

            menu.Button(1, "Affaldshierarkiet", hierarchy)
                .Button(2, "Hjælp Otto", quizStart)
                .Button(3, "Hvad sker der med...?", aluminium)
                .Button(4, "Mød Otto på RCV", rcv);

            await db.SaveChangesAsync(ct);

            // The start screen is set in a second save. The project and its screens reference each other,
            // and EF cannot insert two rows that point at each other in a single save.
            project.Update(project.Name, menu.Id, project.Appearance);
            AddGuests(project.Id, quiz.Id, questions);
            await db.SaveChangesAsync(ct);

            // The kiosk only shows published versions. Publishing goes through the normal use case,
            // which also checks the rules (a start screen, exactly one correct answer per question).
            var published = await publish.PublishAsync(project.Id, ct);
            if (published.IsFailed)
                throw new InvalidOperationException(
                    "Could not publish the seeded exhibition: " + string.Join(" ", published.Errors.Select(e => e.Message)));

            logger.LogInformation("Seeded and published the Otto Odder exhibition ({Pages} pages, {Guests} saved scores).",
                pages.Count, Guests.Length);
        }

        private void AddGuests(Guid projectId, Guid quizId, IReadOnlyList<Question> questions)
        {
            foreach (var (nickname, correct) in Guests)
            {
                var session = Session.Create(projectId);
                db.Sessions.Add(session);

                // The first "correct" questions are answered right and the rest wrong, so the stored results
                // match the saved score and the statistics agree with the leaderboard.
                for (var i = 0; i < questions.Count; i++)
                {
                    var answer = i < correct
                        ? questions[i].Answers.Single(a => a.IsCorrect)
                        : questions[i].Answers.First(a => !a.IsCorrect);
                    db.QuizResults.Add(QuizResult.Create(session.Id, questions[i], answer));
                }

                db.Users.Add(User.Create(nickname, quizId, session.Id, new Score(correct, questions.Count)));
            }
        }

        // Creates pages in display order. Each page keeps the template it was built from,
        // because ModdedTemplate.SetItem checks every value against that template's slots.
        private sealed class PageBuilder(OkolarietDbContext db, Guid projectId)
        {
            public int Count { get; private set; }

            public PageRef Add(string templateType, string title, string? buttonColor = null)
            {
                var template = TemplateCatalog.Find(templateType)
                    ?? throw new InvalidOperationException($"TemplateCatalog has no template called '{templateType}'.");
                var appearance = buttonColor is null ? null : new Appearance(null, buttonColor, null, null);
                var page = ModdedTemplate.Create(projectId, template, title, appearance, sortOrder: Count++);
                db.ModdedTemplates.Add(page);
                return new PageRef(page, template);
            }
        }

        // A page plus its template, with short helpers for filling slots. Follows the kiosk's path convention:
        // a menu button points at the first page of its path, and each page points at the next through "next".
        private sealed record PageRef(ModdedTemplate Page, Template Template)
        {
            public Guid Id => Page.Id;

            public PageRef Text(string slotKey, string text)
            {
                Page.SetItem(Template, slotKey, text, null, null);
                return this;
            }

            public PageRef Button(int number, string label, PageRef firstPage)
            {
                Page.SetItem(Template, $"button{number}", label, null, firstPage.Id);
                return this;
            }

            public void Next(PageRef nextPage) =>
                Page.SetItem(Template, Domain.Entities.Template.NextSlotKey, null, null, nextPage.Id);
        }
    }
}
