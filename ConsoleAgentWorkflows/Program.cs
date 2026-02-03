
using Azure.AI.OpenAI;
using Azure.Identity;
using ConsoleAgentWorkflows.Executors;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

Console.WriteLine("Hello, Agent Workflows!");

IChatClient chatClientAzure = new AzureOpenAIClient(
        new Uri("https://ai-foundry-project-bk-resource.cognitiveservices.azure.com"),
        new DefaultAzureCredential())
    .GetChatClient("gpt-4.1")
    .AsIChatClient();


await RunSimpleAgentWorkflow(chatClientAzure);


static async Task RunSimpleAgentWorkflow(IChatClient chatClient)
{
    var writerAgent = chatClient.AsAIAgent(
    instructions: "You are a writer which creates short stories on provided topics.",
    name: "WriterAgent",
    tools: []);

    var auditorAgent = chatClient.AsAIAgent(
        instructions: "You are an auditor which reviews and provides feedback on the stories created by the writer.",
        name: "AuditorAgent",
        tools: []);

    // option 1: build workflow with agents directly
    var workflow = new WorkflowBuilder(start: writerAgent)
                .AddEdge(source: writerAgent, target: auditorAgent)
                .Build();

    // option 2: build workflow with executors
    //workflow = AgentWorkflowBuilder.BuildSequential([writerAgent, auditorAgent]);

    await using StreamingRun run = await InProcessExecution.StreamAsync(workflow, new ChatMessage(ChatRole.User, "The topic is: 'Enshitification'"));

    await run.TrySendMessageAsync(new TurnToken(emitEvents: true));
    await foreach (WorkflowEvent evt in run.WatchStreamAsync())
    {
        if (evt is AgentResponseUpdateEvent executorComplete)
        {
            //Console.WriteLine($"{executorComplete.ExecutorId}: {executorComplete.Data}");
            Console.Write(executorComplete.Data);
        }
    }
    Console.WriteLine("\nMermaid Diagram:");
    Console.WriteLine(workflow.ToMermaidString());
}

static async Task RunSimpleWorkflow()
{
    // Create the executors
    Func<string, string> uppercaseFunc = s => s.ToUpperInvariant();
    var uppercase = uppercaseFunc.BindAsExecutor("UppercaseExecutor");

    ReverseTextExecutor reverse = new();

    // Build the workflow by connecting executors sequentially
    WorkflowBuilder builder = new(uppercase);
    builder.AddEdge(uppercase, reverse).WithOutputFrom(reverse);
    var workflow = builder.Build();

    // Execute the workflow with input data
    await using Run run = await InProcessExecution.RunAsync(workflow, "Hello, World!");
    foreach (WorkflowEvent evt in run.NewEvents)
    {
        if (evt is ExecutorCompletedEvent executorComplete)
        {
            Console.WriteLine($"{executorComplete.ExecutorId}: {executorComplete.Data}");
        }
    }
}