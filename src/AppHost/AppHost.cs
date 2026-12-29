var builder = DistributedApplication.CreateBuilder(args);

var tenantId = builder.AddParameter("meetupplanner-tenant-id");
var apiClientId = builder.AddParameter("meetupplanner-api-client-id");

var entraApi = builder.AddExistingEntraIdApplication("meetupplanner-api", tenantId, apiClientId);

// Add a SQL Server container
var sqlServer = builder.AddSqlServer("sqlserver", port: 1433)
    .WithDataVolume("meetuppplanner")
    .WithImage("mssql/server", "latest")
    .WithLifetime(ContainerLifetime.Persistent);

var database = sqlServer.AddDatabase("MeetupPlannerDb", "MeetupPlanner");

// Add a database connection string
var dbConnectionString = builder.AddConnectionString("MeetupPlanner");

var storage = builder.AddAzureStorage("assetStorage")
    .RunAsEmulator(c => {
        c.WithDataVolume("meetupplanner-azurite")
         .WithLifetime(ContainerLifetime.Persistent);
    })
    .AddBlobs("assets");

// Projects
var api = builder.AddDotnetProject("api", "../MeetupPlanner.Api")
    .WaitFor(dbConnectionString)
    .WithReference(dbConnectionString)
    .WithReference(entraApi)
    .WithReference(database)
    .WaitFor(database);

var web = builder.AddViteApp("web", "../Web")
    .WaitFor(api)
    .WithReference(api);

var adminWeb = builder.AddViteApp("admin-frontend", "../MeetupPlanner.AdminReact")
    .WithReference(api);

var bff = builder.AddDotnetProject("bff", "../MeetupPlanner.Bff")
    .WithReference(api)
    .WithReference(entraApi)
    .WithReference(adminWeb)
    .WithReference(storage).WaitFor(storage)
    //.WithEnvironment("OpenIDConnectSettings__ClientSecret", openIDConnectSettingsClientSecret)
    .WithExternalHttpEndpoints();

adminWeb.WithReference(bff);

builder.AddDotnetProject("meetupplanner-migrationsworker", "../MeetupPlanner.MigrationsWorker")
    .WaitFor(dbConnectionString)
    .WithReference(dbConnectionString)
    //.WithReference(database).WaitFor(database)
    //.WithEnvironment(async context =>
    //{
    //    context.EnvironmentVariables["ConnectionStrings__MeetupPlanner"] = await database.Resource.ConnectionStringExpression.GetValueAsync(CancellationToken.None) ?? string.Empty;
    //})
    .WithExplicitStart();

builder.Build().Run();






//.WithEnvironment("Authentication__KeyCloak__Authority", () => keycloak.GetEndpoint("http")!.Url.TrimEnd('/') + "/realms/meetupplanner")
//.WithEnvironment("Authentication__KeyCloak__RevocationEndpoint", () => keycloak.GetEndpoint("http")!.Url.TrimEnd('/') + "/realms/meetupplanner/protocol/openid-connect/revoke")
//.WithEnvironment("Frontend__DevServer", () => adminWeb.GetEndpoint("http")!.Url)
//api.WithEnvironment("Cors__AllowedOrigins", () => bff.GetEndpoint("http")!.Url.TrimEnd('/'));
//api.WithEnvironment("KeyCloak__Authority", () => keycloak.GetEndpoint("http")!.Url.TrimEnd('/') + "/realms/meetupplanner");
//api.WithEnvironment("KeyCloak__ClientId", "admin-bff");
//api.WithEnvironment("KeyCloak__RequireHttpsMetadata", "false");

//builder.AddMcpInspector("mcp-inspector")
//    .WaitFor(api)
//    .WithMcpServer(api, path: "/mcp");

//var reverse_proxy = builder.AddYarp("reverse-proxy")
//    .WithConfiguration(config =>
//    {
//        config.AddRoute("/api/{**catch-all}", api)
//            .WithTransformPathRemovePrefix("/api");

//        config.AddRoute("/admin/{**catch-all}", bff)
//            .WithTransformPathRemovePrefix("/admin")
//            .WithTransformForwarded()
//            .WithTransformUseOriginalHostHeader()
//            .WithTransformRequestHeader("X-Forwarded-Prefix", "/admin")
//            .WithTransformXForwarded(xPrefix: Yarp.ReverseProxy.Transforms.ForwardedTransformActions.Append);

//        config.AddRoute("/web/{**catch-all}", web)
//            .WithTransformPathRemovePrefix("/web");
//    })
//    .WithExternalHttpEndpoints()
//    .PublishWithStaticFiles(web);
