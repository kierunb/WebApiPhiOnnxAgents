using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.DevUI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;
using Microsoft.Extensions.AI;
using Microsoft.ML.OnnxRuntimeGenAI;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

IChatClient chatClientAzure = new AzureOpenAIClient(
        new Uri("https://ai-foundry-project-bk-resource.cognitiveservices.azure.com"),
        new DefaultAzureCredential())
    .GetChatClient("gpt-4.1")
    .AsIChatClient();
builder.Services.AddSingleton(chatClientAzure);

//Console.WriteLine("Model loading...");
//string modelPath = @"c:\Models\phi-4-onnx\cpu_and_mobile\cpu-int4-rtn-block-32-acc-level-4\";
//using OnnxRuntimeGenAIChatClient chatClientPhi = new(modelPath);
//Console.WriteLine("Model loaded.");

// dev-ui
builder.Services.AddOpenAIResponses();
builder.Services.AddOpenAIConversations();

// AGUI
builder.Services.AddHttpClient().AddLogging();
builder.Services.AddAGUI();

const string AgentName = "agent-1";
builder.AddAIAgent(AgentName, instructions: "you are agent 1!", chatClient: chatClientAzure);
//builder.AddAIAgent("agent-2", instructions: "you are agent 2!", chatClient: chatClientPhi);

var app = builder.Build();

app.MapOpenAIResponses();
app.MapOpenAIConversations();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapDevUI();     // url: /devui
}

//app.UseHttpsRedirection();

app.MapGet("/talk/{q}", (string q, [FromKeyedServices(AgentName)] AIAgent agent) => {
    return agent.RunAsync(q);
});


app.MapAGUI("/ag-ui", app.Services.GetKeyedService<AIAgent>(AgentName)!);

app.MapScalarApiReference("/docs");
app.Run();

