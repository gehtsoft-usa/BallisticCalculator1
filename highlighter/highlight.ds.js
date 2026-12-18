/*
Language: docgen source (.ds)
Description: Docgen documentation source markup: @-tags, BBCode and code fences.
Category: markup
*/

function hljsDefineDocgen(hljs) {
  var TAG_NAME = /@[A-Za-z][\w-]*/;
  var LINE_START = /^[ \t]*!?[ \t]*/;

  var BBCODE = {
    scope: 'name',
    begin: /\[\/?[A-Za-z][\w-]*/,
    end: /\]/,
    contains: [
      {
        scope: 'string',
        begin: /=/,
        end: /(?=\])/,
        excludeBegin: true
      }
    ],
    relevance: 0
  };

  return {
    name: 'docgen',
    aliases: ['docgen'],
    contains: [
      {
        scope: 'meta',
        match: /^[ \t]*```[+-]?[\w#+.-]*[ \t]*$/
      },
      {
        match: [LINE_START, TAG_NAME, /=/, /.*$/],
        scope: { 2: 'keyword', 3: 'operator', 4: 'string' },
        relevance: 5
      },
      {
        match: [LINE_START, TAG_NAME],
        scope: { 2: 'keyword' },
        relevance: 5
      },
      BBCODE
    ]
  };
}
