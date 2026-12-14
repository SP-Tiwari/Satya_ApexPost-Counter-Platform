using System.Collections.Concurrent;
using System.Reflection;

namespace ApexPost.Api.IntegrationTests;

// A4 investigation 3: the dump showed a static dictionary rooting one entry per
// request for the life of the process. A static field holding a collection
// that can grow is a root the garbage collector never releases, so the API
// assembly must not declare one. Per-request data belongs in the request's
// services; a real cache needs a size limit and expiry (IMemoryCache).
public sealed class MemoryRetentionTests
{
	private static readonly Type[] GrowableCollections =
	[
		typeof(List<>), typeof(Dictionary<,>), typeof(HashSet<>), typeof(Queue<>), typeof(Stack<>),
		typeof(LinkedList<>), typeof(SortedDictionary<,>), typeof(SortedList<,>), typeof(SortedSet<>),
		typeof(ConcurrentDictionary<,>), typeof(ConcurrentBag<>), typeof(ConcurrentQueue<>), typeof(ConcurrentStack<>)
	];

	[Fact]
	public void ApiAssembly_HasNoStaticFieldHoldingAGrowableCollection()
	{
		// The project's own types only: the OpenAPI source generator adds a
		// static cache of the XML comments, which is filled once and bounded.
		var offenders = typeof(Program).Assembly
			.GetTypes()
			.Where(type => type.Namespace?.StartsWith("ApexPost", StringComparison.Ordinal) == true)
			.SelectMany(type => type.GetFields(
				BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
			.Where(field => !field.IsLiteral && IsGrowableCollection(field.FieldType))
			.Select(field => $"{field.DeclaringType!.FullName}.{field.Name}")
			.ToArray();

		Assert.Empty(offenders);
	}

	private static bool IsGrowableCollection(Type type) =>
		type.IsGenericType && GrowableCollections.Contains(type.GetGenericTypeDefinition());
}
