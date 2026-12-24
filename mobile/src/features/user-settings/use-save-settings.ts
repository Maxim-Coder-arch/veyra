import {
  useMutation,
  useQueryClient,
  type QueryKey,
} from "@tanstack/react-query";

export function useSaveSettings<T>(
  resource: {
    options: (userId: string) => { queryKey: QueryKey };
    update: (fields: Partial<T>) => Promise<T>;
  },
  userId: string,
) {
  const client = useQueryClient();
  const key = resource.options(userId).queryKey;

  return useMutation({
    mutationFn: resource.update,
    scope: { id: JSON.stringify(key) },
    onSuccess: async (saved: T) => {
      await client.cancelQueries({ queryKey: key, exact: true });
      client.setQueryData(key, saved);
    },
  });
}
