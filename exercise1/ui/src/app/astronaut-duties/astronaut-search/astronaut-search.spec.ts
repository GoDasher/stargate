import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AstronautSearch } from './astronaut-search';

describe('AstronautSearch', () => {
  let fixture: ComponentFixture<AstronautSearch>;
  let page: HTMLElement;
  let searches: string[];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AstronautSearch],
    }).compileComponents();

    fixture = TestBed.createComponent(AstronautSearch);
    page = fixture.nativeElement as HTMLElement;
    searches = [];
    fixture.componentInstance.search.subscribe((name) => searches.push(name));
    await fixture.whenStable();
  });

  function nameInput(): HTMLInputElement {
    return page.querySelector('input')!;
  }

  async function typeName(name: string) {
    nameInput().value = name;
    nameInput().dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function submitForm() {
    page.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  }

  it('emits the entered name when the form is submitted', async () => {
    await typeName('Sally Ride');
    await submitForm();

    expect(searches).toEqual(['Sally Ride']);
  });

  it('trims spaces around the name', async () => {
    await typeName('  Sally Ride  ');
    await submitForm();

    expect(searches).toEqual(['Sally Ride']);
  });

  it('does not emit when the name is blank and shows why', async () => {
    await typeName('   ');
    await submitForm();

    expect(searches).toEqual([]);
    const error = page.querySelector('#astronaut-name-error');
    expect(error?.textContent?.trim()).toBe('Enter a name');
    expect(nameInput().getAttribute('aria-describedby')).toBe('astronaut-name-error');
    expect(nameInput().getAttribute('aria-invalid')).toBe('true');
  });

  it('does not show the error before the user has tried to search', () => {
    expect(page.querySelector('#astronaut-name-error')).toBeNull();
  });

  it('labels the name input', () => {
    const label = page.querySelector(`label[for="${nameInput().id}"]`);

    expect(nameInput().id).not.toBe('');
    expect(label?.textContent?.trim()).toBe('Astronaut name');
  });
});
