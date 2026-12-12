using System.Text;
using UnityEngine;

namespace StarterKit.Features.Saving.UI
{
    // Only serializable DTOs belong here. Convert immutable gameplay snapshots outside the store.
    public sealed class UnityJsonSaveCodec<T> : ISaveCodec<T>
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        public byte[] Encode(T value) => Utf8.GetBytes(JsonUtility.ToJson(value));
        public T Decode(byte[] bytes) => JsonUtility.FromJson<T>(Utf8.GetString(bytes));
    }
}
