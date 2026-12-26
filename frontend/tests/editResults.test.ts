import { describe, expect, it } from 'vitest';
import { editPayload, editTab, isEdited, parseEditTab, type EditableNote } from '../src/lib/editResults';

const note = (edited: string[]): EditableNote => ({
  id: 'a', title: 'A', path: 'a.md', hash: 'h', locked: false, edited,
  excerpts: [{ start: 0, end: 2, text: 'one\ntwo', matches: 1 }, { start: 5, end: 6, text: 'six', matches: 1 }]
});

describe('editable results', () => {
  it('sends only the parts that changed', () => {
    expect(isEdited(note(['one\ntwo', 'six']))).toBe(false);
    expect(editPayload([note(['one\ntwo', '6'])])).toEqual([{ id: 'a', hash: 'h', edits: [{ start: 5, end: 6, text: '6' }] }]);
  });

  it('keeps the scope in the tab', () => {
    const scope = { find: 'x "y"', ids: ['1', '2'], from: 'My view' };
    expect(parseEditTab(editTab(scope).arg)).toEqual(scope);
    expect(parseEditTab('something else')).toBeNull();
    expect(parseEditTab('edit:{broken')).toEqual({});
  });
});
