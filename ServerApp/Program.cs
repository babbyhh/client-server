//Importar as bibliotecas necessárias para operações de rede e manipulação de strings.
using System.Net; 
using System.Net.Sockets; 
using System.Text; 
using System.Collections.Generic; 
using System.Threading.Tasks;
using System.Linq;

// ---------------------------------------------------------------------------------------------------------------------
// CLASSE: TodoItem (Representa uma Tarefa)
// Esta classe define o modelo de dados de cada item na lista: ID, Título e o status 'IsDone'.
// O método ToString() formata a exibição para o cliente (Ex: "1. [X] Título").
// ---------------------------------------------------------------------------------------------------------------------
public class TodoItem
{
    public int Id { get; set; } // ID único da tarefa.
    public string Title { get; set; } // Descrição da tarefa.
    public bool IsDone { get; set; } = false; // Status (Concluída ou Pendente).

    public override string ToString()
    {
        string status = IsDone ? "[X]" : "[ ]"; // Formata [X] se concluída.
        return $"{Id}. {status} {Title}"; // Retorna a string formatada.
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// CLASSE: TCPServer (O Servidor)
// ---------------------------------------------------------------------------------------------------------------------

public class TCPServer
{
    // A lista global é o "banco de dados" de tarefas, acessível por todos os clientes.
    // É estática para ser compartilhada na memória do servidor.
    private const int Port = 8080;
    private const string Ip = "127.0.0.1";

    private static List<TodoItem> TodoList = new List<TodoItem>();
    private static int nextId = 1;

    // O método Main configura o endereço, cria o Socket principal (listener)
    // e o coloca para escutar na Porta 8080.
    // O loop 'while(true)' garante que o servidor esteja sempre ativo e pronto para aceitar conexões.
    public static async Task Main(string[] args)
    {
        IPAddress ipAddress = IPAddress.Parse(Ip);
        IPEndPoint localEndPoint = new IPEndPoint(ipAddress, Port);

        // Criação do Socket do Servidor
        Socket listener = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);

        try
        {
            // Associa e Coloca em Escuta
            listener.Bind(localEndPoint);
            listener.Listen(10);

            Console.WriteLine($"Servidor iniciado. Escutando em {Ip}:{Port}...");
            Console.WriteLine("Aguardando conexões de clientes...");

            // Loop Principal para Aceitar Clientes
            while (true)
            {
                // Aceita a conexão (bloqueante)
                // O await garante que o servidor não consuma CPU esperando uma conexão.
                Socket handler = await listener.AcceptAsync();

                // Trata o cliente em uma nova Task/Thread para permitir múltiplos clientes.
                // Isso é essencial para o servidor ser Multithread e atender N clientes simultaneamente.
                _ = Task.Run(() => HandleClient(handler));
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"Erro crítico no Servidor: {e.Message}");
        }
    }

    // O método HandleClient roda em uma thread separada para cada cliente.
    // É responsável pelo loop de envio/recebimento de comandos.
    private static void HandleClient(Socket clientSocket)
    {
        Console.WriteLine($"\nCliente conectado de: {clientSocket.RemoteEndPoint}");
        byte[] bytes = new byte[1024];
        string data = null;

        try
        {
            while (true)
            {
                // 5. Recebe Dados: Converte bytes da rede em texto (string).
                int bytesRec = clientSocket.Receive(bytes);
                if (bytesRec == 0) break; // Conexão fechada pelo cliente.

                data = Encoding.ASCII.GetString(bytes, 0, bytesRec).Trim();
                Console.WriteLine($"Recebido de {clientSocket.RemoteEndPoint}: {data}");

                string responseMessage;
                string[] parts = data.Split('|'); // Divide a mensagem (Ex: "ADICIONAR|Tarefa")
                string command = parts[0].ToUpper();

                // --- 6. Processamento da Lógica Central (Switch de Comandos) ---
                // O 'switch' direciona o processamento para o comando recebido.
                switch (command)
                {
                    case "ADICIONAR":
                        if (parts.Length > 1)
                        {
                            string title = parts[1];
                            // O lock é obrigatório! Garante que apenas uma thread acesse a lista compartilhada por vez (Thread Safety).
                            lock (TodoList)
                            {
                                TodoList.Add(new TodoItem { Id = nextId, Title = title });
                                responseMessage = $"SUCESSO|Tarefa {nextId} adicionada: {title}";
                                nextId++;
                            }
                        }
                        else
                        {
                            responseMessage = "ERRO|Comando ADICIONAR requer o título da tarefa (Ex: ADICIONAR|Comprar Leite)";
                        }
                        break;

                    case "LISTAR":
                        if (TodoList.Count == 0)
                        {
                            responseMessage = "SUCESSO|Nenhuma tarefa na lista.";
                        }
                        else
                        {
                            // Formata a lista inteira para enviar como uma única resposta
                            responseMessage = "SUCESSO|\n--- Lista de Tarefas ---\n" +
                        string.Join("\n", TodoList.Select(t => t.ToString()));
                        }
                        break;

                    case "CONCLUIR":
                        if (parts.Length > 1 && int.TryParse(parts[1], out int taskId))
                        {
                            lock (TodoList) // Usa lock para modificação segura.
                            {
                                // Procura a tarefa pelo ID
                                TodoItem item = TodoList.FirstOrDefault(t => t.Id == taskId);

                                if (item != null)
                                {
                                    item.IsDone = true; // Marca como concluída.
                                    responseMessage = $"SUCESSO|Tarefa {taskId} marcada como concluida: {item.Title}";
                                }
                                else
                                {
                                    responseMessage = $"ERRO|Tarefa com ID {taskId} não encontrada.";
                                }
                            }
                        }
                        else
                        {
                            responseMessage = "ERRO|Comando CONCLUIR requer um ID válido (Ex: CONCLUIR|1).";
                        }
                        break;

                    default:
                        responseMessage = $"ERRO|Comando desconhecido: {command}. Use ADICIONAR ou LISTAR.";
                        break;
                }
                // --- Fim do Processamento ---

                // 7. Envia Resposta: Converte a string de resposta em bytes e a envia de volta ao cliente.
                byte[] msg = Encoding.ASCII.GetBytes(responseMessage);
                clientSocket.Send(msg);
            }
        }
        catch (SocketException) // Captura exceção de rede (cliente fecha abruptamente).
        {
            Console.WriteLine($"Cliente desconectado de forma inesperada.");
        }
        finally // Bloco que SEMPRE é executado (mesmo com erros).
        {
            // 8. Fecha o Socket do Cliente: Libera os recursos de rede.
            clientSocket.Shutdown(SocketShutdown.Both);
            clientSocket.Close();
            Console.WriteLine($"\nCliente desconectado de: {clientSocket.RemoteEndPoint}");
        }
    }
}