$(function(){ $('form').on('submit',function(){const b=$(this).find('button[type=submit]');if(b.length)b.prop('disabled',true).text('İşleniyor...');}); });
