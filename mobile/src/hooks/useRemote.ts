import { useCallback, useState } from 'react';
import { useFocusEffect } from 'expo-router';
import { errorMessage } from '../api/client';

export function useRemote<T>(loader: () => Promise<T>) {
  const [data, setData] = useState<T | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);

  const run = useCallback(
    async (mode: 'load' | 'refresh') => {
      if (mode === 'refresh') setRefreshing(true);
      try {
        const result = await loader();
        setData(result);
        setError(null);
      } catch (caught) {
        setError(errorMessage(caught));
      } finally {
        setLoading(false);
        setRefreshing(false);
      }
    },
    [loader],
  );

  useFocusEffect(
    useCallback(() => {
      let active = true;
      setLoading(true);
      loader()
        .then((result) => {
          if (!active) return;
          setData(result);
          setError(null);
        })
        .catch((caught: unknown) => {
          if (!active) return;
          setError(errorMessage(caught));
        })
        .finally(() => {
          if (active) setLoading(false);
        });

      return () => {
        active = false;
      };
    }, [loader]),
  );

  return {
    data,
    error,
    loading,
    refreshing,
    refresh: () => run('refresh'),
  };
}
