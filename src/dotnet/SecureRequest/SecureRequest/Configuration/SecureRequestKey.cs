
namespace SecureRequest.Configuration;

/// <summary>
/// Representa uma chave criptográfica configurada para utilização
/// pelo SecureRequest.
/// </summary>
/// <remarks>
/// Cada chave possui um identificador único dentro da configuração
/// e seu respectivo material criptográfico.
///
/// O identificador permite selecionar a chave correta sem transmitir
/// o material criptográfico durante a comunicação.
///
/// As chaves podem possuir períodos de validade para permitir
/// estratégias de rotação e manutenção de chaves anteriores.
/// </remarks>
public sealed class SecureRequestKey
{
    /// <summary>
    /// Obtém o identificador único da chave.
    /// </summary>
    /// <remarks>
    /// O identificador é utilizado para selecionar a chave no cliente
    /// e no servidor. Não representa uma credencial de autenticação.
    /// </remarks>
    public required string Id { get; init; }

    /// <summary>
    /// Obtém o material criptográfico da chave em formato binário.
    /// </summary>
    /// <remarks>
    /// O tamanho e os requisitos do material dependem do algoritmo
    /// criptográfico configurado.
    ///
    /// Este conteúdo é confidencial e nunca deve ser transmitido
    /// no envelope ou registrado em logs.
    /// </remarks>
    public required byte[] Value { get; init; }

    /// <summary>
    /// Obtém a data e hora a partir da qual a chave pode ser considerada válida.
    /// </summary>
    /// <remarks>
    /// Quando não informado, não existe restrição de início de validade.
    /// Recomenda-se utilizar valores com offset UTC.
    /// </remarks>
    public DateTimeOffset? ValidFrom { get; init; }

    /// <summary>
    /// Obtém a data e hora até a qual a chave pode ser considerada válida.
    /// </summary>
    /// <remarks>
    /// Quando não informado, não existe restrição de término de validade.
    /// Recomenda-se utilizar valores com offset UTC.
    /// </remarks>
    public DateTimeOffset? ValidUntil { get; init; }

    /// <summary>
    /// Verifica se a chave está dentro do período de validade
    /// para a data e hora informadas.
    /// </summary>
    /// <param name="timestamp">
    /// Data e hora utilizadas para verificar a validade da chave.
    /// </param>
    /// <returns>
    /// <see langword="true"/> quando a data informada está dentro
    /// do período de validade; caso contrário, <see langword="false"/>.
    /// </returns>
    public bool IsValidAt(DateTimeOffset timestamp)
    {
        if (ValidFrom.HasValue && timestamp < ValidFrom.Value)
            return false;

        if (ValidUntil.HasValue && timestamp > ValidUntil.Value)
            return false;

        return true;
    }
}
