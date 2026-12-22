export function passwordProblems(password: string) {
  const problems: string[] = [];
  if (password.length < 8) problems.push('Senha deve ter no mínimo 8 caracteres.');
  if (password.length > 128) problems.push('Senha deve ter no máximo 128 caracteres.');
  if (!/[a-z]/.test(password)) problems.push('Senha deve ter pelo menos uma letra minúscula.');
  if (!/[A-Z]/.test(password)) problems.push('Senha deve ter pelo menos uma letra maiúscula.');
  if (!/[0-9]/.test(password)) problems.push('Senha deve ter pelo menos um número.');
  if (!/[^a-zA-Z0-9]/.test(password)) problems.push('Senha deve ter pelo menos um símbolo.');
  return problems;
}
