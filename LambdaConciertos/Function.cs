using Amazon;
using Amazon.Lambda.Core;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Azure.AI.OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace LambdaConciertos
{
    public class Function
    {
        public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
        {
            try
            {
                string pregunta = request.Body;

                IAmazonSecretsManager secretClient = new AmazonSecretsManagerClient(RegionEndpoint.USEast1);
                GetSecretValueRequest secretRequest = new GetSecretValueRequest { SecretId = "MiClaveOpenAI" };
                GetSecretValueResponse secretResponse = await secretClient.GetSecretValueAsync(secretRequest);

                var secretDictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(secretResponse.SecretString);
                string apiKey = secretDictionary["ApiKey"];

                string endpoint = "https://pacoopenai3430-resource.services.ai.azure.com/";

                AzureOpenAIClient aiClient = new AzureOpenAIClient(new Uri(endpoint), new ApiKeyCredential(apiKey));

                ChatClient chatClient = aiClient.GetChatClient("gpt-4.1");

                ChatCompletion completion = await chatClient.CompleteChatAsync(
                [
                    new SystemChatMessage("Eres un asistente experto en conciertos de música. Responde a las preguntas de forma clara, directa y concisa."),
                    new UserChatMessage(pregunta)
                ]);

                string respuestaIA = completion.Content[0].Text;

                return new APIGatewayProxyResponse
                {
                    StatusCode = 200,
                    Headers = new Dictionary<string, string>
                    {
                        { "Content-Type", "text/plain" },
                        { "Access-Control-Allow-Origin", "*" }
                    },
                    Body = respuestaIA
                };
            }
            catch (Exception ex)
            {
                return new APIGatewayProxyResponse
                {
                    StatusCode = 500,
                    Body = "Error en el Lambda: " + ex.Message
                };
            }
        }
    }
}