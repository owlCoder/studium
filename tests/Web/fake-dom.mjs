// Minimalan zamenski DOM za testove kartice, bez pregledača i bez paketa.
// Nema innerHTML: ako ga kartica postavi, nastaje obično polje koje test kartice prepoznaje (bez izuzetka).

export class FakeElement {
  constructor(tagName) {
    this.tagName = tagName.toUpperCase();
    this.className = "";
    this.id = "";
    this.children = [];
    this.attributes = new Map();
    this._text = "";
    this._hasText = false;
    this.hidden = false;
    this.listeners = new Map();
  }

  addEventListener(type, listener) {
    const list = this.listeners.has(type) ? this.listeners.get(type) : [];
    list.push(listener);
    this.listeners.set(type, list);
  }

  click() {
    const listeners = this.listeners.has("click") ? this.listeners.get("click") : [];
    for (const listener of listeners) {
      listener({ type: "click", target: this });
    }
  }
  setAttribute(name, value) {
    this.attributes.set(name, String(value));
  }

  getAttribute(name) {
    return this.attributes.has(name) ? this.attributes.get(name) : "";
  }

  hasAttribute(name) {
    return this.attributes.has(name);
  }

  append(...nodes) {
    this.children.push(...nodes);
  }

  replaceChildren(...nodes) {
    this.children = [...nodes];
  }

  get textContent() {
    return this._hasText ? this._text : this.children.map(child => child.textContent).join("");
  }

  set textContent(value) {
    this._text = String(value);
    this._hasText = true;
    this.children = [];
  }

  find(predicate) {
    for (const child of this.children) {
      if (predicate(child)) {
        return child;
      }
      const nested = child.find(predicate);
      if (nested.exists) {
        return nested;
      }
    }
    return NOT_FOUND;
  }

  get exists() {
    return this !== NOT_FOUND;
  }

  byClass(className) {
    return this.find(element => element.className === className);
  }
}

// Prazan element: find ga vraća kad ništa ne nađe (umesto null).
const NOT_FOUND = new FakeElement("");

export const fakeDocument = {
  createElement: tagName => new FakeElement(tagName)
};
