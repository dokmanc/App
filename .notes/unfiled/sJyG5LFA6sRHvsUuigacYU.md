## Explanation

`dataset` is a standard DOM API feature. The dataset property is a standard DOM API that provides access to all data-* attributes on an HTML element.

For example, if you have:

```html
<button 
    data-rate-action="create"
    data-rate-name="Test" 
    data-rate-amount="100">Add Rate</button>
```

Then:

•	button.dataset.rateAction → "create" 
•	button.dataset.rateName → "Test"
•	button.dataset.rateAmount → "100"
