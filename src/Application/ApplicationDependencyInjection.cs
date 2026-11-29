using Application.Helpers;
using Application.Helpers.Interfaces;
using Application.InBoundPort;
using Application.InBoundPort.AuthUseCases;
using Application.InBoundPort.INicknameUseCases;
using Application.InBoundPort.IProjectUseCases;
using Application.InBoundPort.IStaffUseCases;
using Application.InBoundPort.IAnswerUseCases;
using Application.InBoundPort.IQuestionUseCases;
using Application.InBoundPort.IAssetUseCases;
using Application.InBoundPort.ITemplateUseCases;
using Application.InBoundPort.IModdedTemplateUseCases;
using Application.InBoundPort.IQuizResultUseCases;
using Application.InBoundPort.IUserUsecases;
using Application.InBoundPort.ISessionUseCase;
using Application.UseCases.Auth;
using Application.UseCases.Nickname;
using Application.UseCases.Projects;
using Application.UseCases.Staff;
using Application.UseCases.Answers;
using Application.UseCases.Questions;
using Application.UseCases.Assets;
using Application.UseCases.Templates;
using Application.UseCases.ModdedTemplates;
using Application.UseCases.QuizResults;
using Application.UseCases.Users;
using Application.UseCases.Sessions;
using Domain.Services;
using Domain.ValueObjects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Application.InBoundPort.IVersionUseCases;
using Application.UseCases.Versions;
using Application.InBoundPort.IStatisticsUseCases;
using Application.UseCases.Statistics;
namespace Application
{
    // Dependency Injection specifically for the applications layers Use Cases
    public static class ApplicationDependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            //General purpose:
            services.TryAddSingleton(TimeProvider.System);

            // Statistics use cases
            services.AddScoped<IGetProjectStatisticsUseCase, GetProjectStatisticsUseCase>();
            services.AddScoped<IGetQuestionStatisticsUseCase, GetQuestionStatisticsUseCase>();
            services.AddScoped<IDeleteProjectResultsUseCase, DeleteProjectResultsUseCase>();
            services.AddScoped<IDeleteQuestionResultsUseCase, DeleteQuestionResultsUseCase>();

            // Nickname use cases
            services.AddScoped<IAddWordAsync, AddWordUseCase>();
            services.AddScoped<IDeleteWordAsync, DeleteWordUseCase>();
            services.AddScoped<IListWordsAsync, ListWordsUseCase>();
            services.AddScoped<IGetSuggestionsAsync, GetSuggestionsUseCase>();

            // Staff use cases
            services.AddScoped<IListStaffUseCase, ListStaffUseCase>();
            services.AddScoped<IGetStaffUseCase, GetStaffUseCase>();
            services.AddScoped<ICreateStaffUseCase, CreateStaffUseCase>();
            services.AddScoped<IUpdateStaffUseCase, UpdateStaffUseCase>();
            services.AddScoped<IDeleteStaffUseCase, DeleteStaffUseCase>();
            services.AddScoped<ISetStaffPasswordUseCase, SetStaffPasswordUseCase>();

            // Auth
            services.AddSingleton(new PasswordPolicy());
            services.AddSingleton<IPasswordValidatorService, PasswordValidatorService>();
            services.AddScoped<ITokenIssuer, TokenIssuer>();
            services.AddScoped<ILoginUseCase, LoginUseCase>();
            services.AddScoped<IRefreshTokensUseCase, RefreshTokensUseCase>();
            services.AddScoped<ILogoutUseCase, LogoutUseCase>();

            //Project
            services.AddScoped<IListProjectsUseCase, ListProjectsUseCase>();
            services.AddScoped<IGetProjectUseCase, GetProjectUseCase>();
            services.AddScoped<ICreateProjectUseCase, CreateProjectUseCase>();
            services.AddScoped<IUpdateProjectUseCase, UpdateProjectUseCase>();
            services.AddScoped<IDeleteProjectUseCase, DeleteProjectUseCase>();

            //PublishedVersionProject
            services.AddScoped<IListVersionsUseCase, ListVersionsUseCase>();
            services.AddScoped<IPublishVersionUseCase, PublishVersionUseCase>();
            services.AddScoped<IGetLatestVersionUseCase, GetLatestVersionUseCase>();
            services.AddScoped<IGetDraftVersionUseCase, GetDraftVersionUseCase>();
            // Question use cases
            services.AddScoped<IListQuestionsUseCase, ListQuestionsUseCase>();
            services.AddScoped<IGetQuestionUseCase, GetQuestionUseCase>();
            services.AddScoped<ICreateQuestionUseCase, CreateQuestionUseCase>();
            services.AddScoped<IUpdateQuestionUseCase, UpdateQuestionUseCase>();
            services.AddScoped<IDeleteQuestionUseCase, DeleteQuestionUseCase>();

            // Answer use cases
            services.AddScoped<ICreateAnswerUseCase, CreateAnswerUseCase>();
            services.AddScoped<IUpdateAnswerUseCase, UpdateAnswerUseCase>();
            services.AddScoped<IDeleteAnswerUseCase, DeleteAnswerUseCase>();

            // Asset use cases
            services.AddScoped<IListAssetsUseCase, ListAssetsUseCase>();
            services.AddScoped<IGetAssetUseCase, GetAssetUseCase>();
            services.AddScoped<IUploadAssetUseCase, UploadAssetUseCase>();
            services.AddScoped<IDeleteAssetUseCase, DeleteAssetUseCase>();

            // Template use cases
            services.AddScoped<IListTemplatesUseCase, ListTemplatesUseCase>();
            services.AddScoped<IGetTemplateUseCase, GetTemplateUseCase>();

            // ModdedTemplate use cases
            services.AddScoped<IListModdedTemplatesUseCase, ListModdedTemplatesUseCase>();
            services.AddScoped<IGetModdedTemplateUseCase, GetModdedTemplateUseCase>();
            services.AddScoped<ICreateModdedTemplateUseCase, CreateModdedTemplateUseCase>();
            services.AddScoped<IUpdateModdedTemplateUseCase, UpdateModdedTemplateUseCase>();
            services.AddScoped<IDeleteModdedTemplateUseCase, DeleteModdedTemplateUseCase>();
            services.AddScoped<ISetItemUseCase, SetItemUseCase>();
            services.AddScoped<IClearItemUseCase, ClearItemUseCase>();
            // Session
            services.AddScoped<IPostSessionAsync, AddSessionUseCase>();
            services.AddScoped<IGetSessionUseCase, GetSessionUseCase>();


            // User
            services.AddScoped<ICreateUserUseCase, CreateUserUseCase>();
            services.AddScoped<IGetUserUseCase, GetUserUseCase>();
            services.AddScoped<IDeleteUserUseCase, DeleteUserUseCase>();
            services.AddScoped<IClearQuizLeaderboardUseCase, ClearQuizLeaderboardUseCase>();
            services.AddScoped<IListUsersUseCase, ListUsersUseCase>();

            // Quiz
            services.AddScoped<ISubmitQuizResultUseCase, SubmitQuizResultUseCase>();

            return services;
        }
    }
}
