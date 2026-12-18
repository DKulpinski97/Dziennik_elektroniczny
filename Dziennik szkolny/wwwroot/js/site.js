function pokazHaslo(button) {
  const input = button.parentElement.querySelector("input");
  input.type = input.type === "password" ? "text" : "password";
  button.textContent = input.type === "password" ? "Pokaż" : "Ukryj";
}
