//Importar as bibliotecas necessárias para operações de rede e manipulação de strings.
using System; 
using System.Net; 
using System.Net.Sockets; 
using System.Text; 


public class TCPClient 
{
    private const int Port = 8080; // Define a porta que o cliente tentará se conectar ao servidor.
    private const string Ip = "127.0.0.1"; // Define o endereço IP do servidor (neste caso, o localhost).

    public static void Main(string[] args) 
    {
        Socket sender = null; // Declara a variável Socket e a inicializa como nula.
        try 
        {
            IPAddress ipAddress = IPAddress.Parse(Ip); // Converte o IP de string para objeto IPAddress.
            IPEndPoint remoteEndPoint = new IPEndPoint(ipAddress, Port); // Combina IP e Porta no EndPoint de destino.

            sender = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp); // Cria o socket do cliente para comunicação TCP.
            sender.Connect(remoteEndPoint); // **Conecta** o socket ao servidor remoto.

            Console.WriteLine($"Conectado ao Servidor de Tarefas em {Ip}:{Port}"); // Mensagem de conexão bem-sucedida.
            Console.WriteLine("\n--- Comandos Disponíveis ---"); // Exibe o menu de comandos.
            Console.WriteLine("ADICIONAR|Título da Tarefa (Ex: ADICIONAR|Comprar Pão)"); // Instrução para adicionar.
            Console.WriteLine("LISTAR"); // Instrução para listar.
            Console.WriteLine("CONCLUIR|ID da Tarefa (Ex: CONCLUIR|1)"); // Instrução para concluir.
            Console.WriteLine("SAIR"); // Instrução para sair.
            Console.WriteLine("--------------------------\n");

            while (true) // Loop de comunicação: permite enviar múltiplos comandos.
            {
                Console.Write(">> Digite o comando: "); // Prompt de entrada para o usuário.
                string input = Console.ReadLine(); // Lê o comando digitado pelo usuário.

                if (input.ToLower() == "sair") // Verifica se o usuário digitou "sair".
                {
                    break; // Sai do loop 'while' e vai para o bloco 'finally'.
                }

                string messageToSend = input.Trim(); // Remove espaços extras da mensagem.

                if (string.IsNullOrWhiteSpace(messageToSend)) continue; // Se estiver vazia, volta ao início do loop.

                byte[] msg = Encoding.ASCII.GetBytes(messageToSend); // Converte a mensagem (string) em bytes ASCII.
                sender.Send(msg); // **Envia** os bytes (o comando) para o servidor.

                byte[] bytes = new byte[1024]; // Cria um buffer para receber a resposta do servidor.
                int bytesRec = sender.Receive(bytes); // **Recebe** a resposta (o código fica bloqueado aqui esperando).
                string response = Encoding.ASCII.GetString(bytes, 0, bytesRec); // Converte a resposta em bytes para string.

                Console.WriteLine("\n=== Resposta do Servidor ==="); // Início da exibição da resposta.
                if (response.StartsWith("SUCESSO|")) // Verifica se a resposta começa com "SUCESSO|".
                {
                    Console.ForegroundColor = ConsoleColor.Green; 
                    // Exibe a resposta, removendo o prefixo "SUCESSO|".
                    Console.WriteLine(response.Substring("SUCESSO|".Length).Trim());
                }
                else if (response.StartsWith("ERRO|")) // Verifica se a resposta começa com "ERRO|".
                {
                    Console.ForegroundColor = ConsoleColor.Red; 
                    // Exibe o erro, removendo o prefixo "ERRO|".
                    Console.WriteLine(response.Substring("ERRO|".Length).Trim());
                }
                else // Se não tiver prefixo conhecido...
                {
                    Console.WriteLine(response); // Exibe a resposta como veio.
                }
                Console.ResetColor(); // Restaura a cor padrão do console.
                Console.WriteLine("============================"); // Fim da exibição.
            }
        }
        catch (SocketException se) // Captura erros específicos de rede (ex: servidor offline).
        {
            Console.WriteLine($"\n[ERRO] Falha ao conectar. Verifique se o Servidor está rodando e a porta {Port} está livre. {se.Message}"); // Mensagem de erro de conexão.
        }
        catch (Exception e) // Captura qualquer outro erro inesperado.
        {
            Console.WriteLine($"\n[ERRO] Ocorreu um erro inesperado: {e.Message}"); // Mensagem de erro geral.
        }
        finally // Bloco que é EXECUTADO SEMPRE (usado para limpeza de recursos).
        {
            if (sender != null) // Verifica se o socket foi criado antes de tentar fechar.
            {
                sender.Shutdown(SocketShutdown.Both); // Desativa o envio e a recepção no socket (fechamento elegante).
                sender.Close(); // Fecha o socket e libera os recursos do sistema.
                Console.WriteLine("\nConexão encerrada. Pressione qualquer tecla para fechar."); // Mensagem de encerramento.
                Console.ReadKey(); // Aguarda uma tecla para manter a janela aberta.
            }
        }
    }
}