
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.ML.OnnxRuntimeGenAI;
using System.ComponentModel;

Console.WriteLine("Hello, Onnx!");

//string modelPath = @"c:\Models\Phi-4-mini-instruct-onnx\cpu_and_mobile\cpu-int4-rtn-block-32-acc-level-4\";
//string modelPath = @"c:\Models\phi-4-onnx\cpu_and_mobile\cpu-int4-rtn-block-32-acc-level-4\";
//Console.WriteLine($"Model {Path.GetDirectoryName(modelPath)} loading...");

//using OnnxRuntimeGenAIChatClient chatClientPhi = new(modelPath);
//var phiAgent = chatClientPhi.CreateAIAgent(
//    instructions: "You are a helpful assistant which answers questions.",
//    name: "PhiAgent");

IChatClient chatClientAzure = new AzureOpenAIClient(
        new Uri("https://ai-foundry-project-bk-resource.cognitiveservices.azure.com"),
        new DefaultAzureCredential())
    .GetChatClient("gpt-4.1")
    .AsIChatClient();

var weatherTool = AIFunctionFactory.Create(GetWeather);

var agent = chatClientAzure.AsAIAgent(
    instructions: "You are a helpful assistant which answers questions.",
    name: "BasicAgent",
    tools: [weatherTool]);

var session = await agent.GetNewSessionAsync();

// Interactive loop
while (true)
{
    Console.Write("You: ");
    string? input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input))
        break;
    Console.WriteLine("Agent: ");
    await foreach (var update in agent.RunStreamingAsync(input, session))
    {
        Console.Write(update);
    }
    Console.WriteLine();
}

[Description("Get the weather for a given location.")]
static string GetWeather([Description("The location to get the weather for.")] string location)
    => $"The weather in {location} is cloudy with a high of 15°C.";